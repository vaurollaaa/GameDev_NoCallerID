using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CctvAnomalyDirector : MonoBehaviour
{
    NightFlow flow;
    CCTVSystem cctv;
    DoorController door;
    GameObject active;
    Coroutine routine;
    bool doorMoved;
    readonly int[] visits = new int[16];
    readonly bool[] sequenceComplete = new bool[16];
    readonly List<GameObject> pool = new List<GameObject>();
    int sequenceFeed = -1;

    public void Init(NightFlow nightFlow, CCTVSystem cctvSystem, DoorController entranceDoor)
    {
        flow = nightFlow;
        cctv = cctvSystem;
        door = entranceDoor;
        pool.Clear();
        if (flow.cctvEvents != null)
        {
            foreach (CctvEvent e in flow.cctvEvents)
            {
                AddToPool(e.figureFirst);
                AddToPool(e.figureRevisit);
            }
        }
        AddToPool(flow.windowFigure);
        AddToPool(flow.anomalyFigure);
    }

    void AddToPool(GameObject g)
    {
        if (g && !pool.Contains(g)) pool.Add(g);
    }

    public void ResetNight()
    {
        System.Array.Clear(visits, 0, visits.Length);
        System.Array.Clear(sequenceComplete, 0, sequenceComplete.Length);
        doorMoved = false;
        sequenceFeed = -1;
        StopRoutine();
        HideActive();
    }

    public bool IsSequenceComplete(int feed)
    {
        if (GameState.Night < 2 || feed < 0 || feed >= sequenceComplete.Length)
            return true;

        return sequenceFeed != feed || sequenceComplete[feed];
    }

    public bool AreRequiredSequencesComplete(int feedCount)
    {
        if (GameState.Night < 2)
            return true;

        int count = Mathf.Min(feedCount, visits.Length);
        for (int i = 0; i < count; i++)
            if (visits[i] > 0 && !sequenceComplete[i])
                return false;
        return true;
    }

    public void OnFeed(int feed)
    {
        StopRoutine();
        HideActive();

        int idx = Mathf.Clamp(feed, 0, visits.Length - 1);
        bool first = visits[idx] == 0;
        visits[idx]++;

        if (GameState.Night == 2 || GameState.Night >= 3)
        {
            sequenceFeed = idx;
            sequenceComplete[idx] = false;
            routine = StartCoroutine(PlaySequence(feed, first, idx));
        }
    }

    IEnumerator PlaySequence(int feed, bool first, int idx)
    {
        if (GameState.Night == 2)
            yield return StartCoroutine(Night2(feed, first));
        else
            yield return StartCoroutine(Night3(feed, first));

        sequenceComplete[idx] = true;
        sequenceFeed = -1;
        routine = null;
    }

    public void OnClosed()
    {
        StopRoutine();
        HideActive();
    }

    void StopRoutine()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }

    void HideActive()
    {
        if (active) active.SetActive(false);
        active = null;
    }

    IEnumerator Night2(int feed, bool first)
    {
        if (feed == 0)
        {
            if (first)
            {
                yield return new WaitForSeconds(0.6f);
                Show(0, 13f, 1.6f, false);
                Pulse(0.3f, 0.5f);
                yield return new WaitForSeconds(2.2f);
                Pulse(0.45f, 0.85f);
                flow.PlaySfx(flow.knockClip);
                Show(0, 8f, 0.8f, false);
                yield return new WaitForSeconds(1.8f);
                Pulse(0.5f, 0.95f);
                flow.PlaySfx(flow.knockClip);
                Show(0, 4.5f, 0.2f, false);
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
                Pulse(0.4f, 0.8f);
                flow.PlaySfx(flow.fallClip);
                Show(0, 3f, 0f, true);
            }
            yield return new WaitForSeconds(1.2f);
        }
        else if (feed == 1)
        {
            if (first)
            {
                yield return new WaitForSeconds(1f);
                cctv.SetSignalLoss(true);
                Pulse(0.6f, 0.95f);
                yield return new WaitForSeconds(1.3f);
                cctv.SetSignalLoss(false);
                Pulse(0.3f, 0.6f);
                yield return new WaitForSeconds(0.5f);
                Show(feed, 7f, 0f, false);
                OpenDoorAjar();
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
                cctv.SetSignalLoss(true);
                yield return new WaitForSeconds(0.7f);
                cctv.SetSignalLoss(false);
                Pulse(0.3f, 0.6f);
                Show(feed, 2.5f, 0f, true);
            }
            yield return new WaitForSeconds(1.2f);
        }
        else
        {
            if (first)
            {
                yield return new WaitForSeconds(1.4f);
                Pulse(0.5f, 0.9f);
                flow.PlaySfx(flow.fallClip);
                Show(feed, 3.6f, 0f, false);
                yield return new WaitForSeconds(2.4f);
                Pulse(0.4f, 0.8f);
                Show(feed, 2.2f, 0f, false);
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
                Pulse(0.45f, 0.85f);
                Show(feed, 1.7f, 0f, true);
            }
            yield return new WaitForSeconds(1.2f);
        }
    }

    IEnumerator Night3(int feed, bool first)
    {
        cctv.SetSignalLoss(true);
        Pulse(0.6f, 0.9f);
        yield return new WaitForSeconds(1.4f);
        cctv.SetSignalLoss(false);
        Show(feed, first ? 8f : 2.5f, 0f, !first);
        Pulse(0.4f, 0.7f);
        yield return new WaitForSeconds(1.5f);
    }

    void Pulse(float duration, float strength)
    {
        if (cctv) cctv.Glitch(duration, strength);
    }

    void OpenDoorAjar()
    {
        if (!door || doorMoved || door.IsOpen) return;
        doorMoved = true;
        door.MoveTo(Mathf.Sign(door.openAngle) * 14f, 1.6f);
    }

    void Show(int feed, float distance, float side, bool revisit)
    {
        GameObject g = Pick(feed, revisit);
        if (!g) return;
        if (active && active != g) active.SetActive(false);

        g.SetActive(false);
        flow.PlaceFigure(g, feed, distance, side);
        g.SetActive(true);
        active = g;
    }

    GameObject Pick(int feed, bool revisit)
    {
        CctvEvent[] events = flow.cctvEvents;
        if (events != null)
        {
            GameObject g = Find(events, feed, true, revisit);
            if (g) return g;
            g = Find(events, feed, false, revisit);
            if (g) return g;
        }
        return pool.Count > 0 ? pool[0] : null;
    }

    static GameObject Find(CctvEvent[] events, int feed, bool sameNight, bool revisit)
    {
        foreach (CctvEvent e in events)
        {
            if (e.feed != feed) continue;
            if (sameNight && e.night != GameState.Night) continue;
            GameObject g = revisit && e.figureRevisit ? e.figureRevisit : (e.figureFirst ? e.figureFirst : e.figureRevisit);
            if (g) return g;
        }
        return null;
    }
}
