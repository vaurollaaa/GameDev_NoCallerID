using System.Collections;
using UnityEngine;

public class CctvAnomalyDirector : MonoBehaviour
{
    NightFlow flow;
    CCTVSystem cctv;
    GameObject entity;
    Coroutine routine;
    int night2Stage;
    int night3Stage;
    bool night2LeftFigureForCamera2;
    bool night2VisitedCamera1AfterMove;

    public int Night2Stage => night2Stage;
    public int Night3Stage => night3Stage;

    public void Init(NightFlow nightFlow, CCTVSystem cctvSystem)
    {
        flow = nightFlow;
        cctv = cctvSystem;

        if (flow.entityCctv)
        {
            entity = flow.entityCctv;
        }
        else if (flow.entityCctvPrefab)
        {
            entity = Instantiate(flow.entityCctvPrefab);
        }
        else
        {
            Debug.LogError("CctvAnomalyDirector requires an entity CCTV model on NightFlow.", flow);
            return;
        }

        entity.name = "entity_cctv";
        entity.SetActive(false);
    }

    public void ResetNight()
    {
        StopRoutine();
        HideEntity();
        night2Stage = 0;
        night3Stage = 0;
        night2LeftFigureForCamera2 = false;
        night2VisitedCamera1AfterMove = false;
    }

    public void OnFeed(int oldFeed, int feed)
    {
        StopRoutine();
        HideEntity();
        if (cctv) cctv.SetSignalLoss(false);

        if (GameState.Night == 2)
            HandleNight2Feed(oldFeed, feed);
        else if (GameState.Night == 3)
            HandleNight3Feed(oldFeed, feed);
    }

    public void OnClosed()
    {
        StopRoutine();
        HideEntity();
        if (cctv) cctv.SetSignalLoss(false);

        if (GameState.Night == 3)
        {
            if (night3Stage == 1) night3Stage = 2;
            else if (night3Stage == 4) night3Stage = 3;
            else if (night3Stage == 5) night3Stage = 6;
        }
    }

    public void ShowWindowShadow()
    {
        if (!entity) return;

        Vector3 position;
        if (flow.windowFigurePoint)
        {
            position = flow.windowFigurePoint.position;
        }
        else if (cctv && cctv.feeds != null && cctv.feeds.Length > 1 && cctv.feeds[1].camera)
        {
            Transform cameraTransform = cctv.feeds[1].camera.transform;
            position = cameraTransform.position + cameraTransform.forward * 2.5f;
        }
        else
        {
            return;
        }

        PlaceOnGround(ref position);
        ShowAt(position, PlayerPosition());
    }

    public void ShowJumpscareFigure()
    {
        if (!entity || !flow.player) return;

        Vector3 position;
        if (flow.windowFigurePoint)
        {
            position = flow.windowFigurePoint.position;
        }
        else if (flow.chair && flow.chair.sitPoint)
        {
            Transform seat = flow.chair.sitPoint;
            position = seat.position + seat.forward * 1.6f;
        }
        else
        {
            Transform playerTransform = flow.player.transform;
            Vector3 forward = flow.player.cameraTransform
                ? flow.player.cameraTransform.forward
                : playerTransform.forward;
            forward.y = 0f;
            position = playerTransform.position + forward.normalized * 1.6f;
        }

        PlaceOnGround(ref position);
        ShowAt(position, PlayerPosition());
    }

    public void HideTransientFigure()
    {
        HideEntity();
    }

    public Transform ShowWinFigure(Vector3 position, Vector3 lookAt)
    {
        if (!entity)
        {
            Debug.LogError("Night 3 victory ending requires an anomaly model.", flow);
            return null;
        }

        PlaceOnGround(ref position);
        ShowAt(position, lookAt);
        return entity.transform;
    }

    void HandleNight2Feed(int oldFeed, int feed)
    {
        if (night2Stage >= 2 && feed == 0)
            night2VisitedCamera1AfterMove = true;

        if (night2Stage == 1 && oldFeed == 2 && feed != 2)
            night2LeftFigureForCamera2 = true;

        if (feed != 2) return;

        if (night2Stage == 0 && flow.HasSeenCctvFeed(0) && flow.HasSeenCctvFeed(1))
        {
            night2Stage = 1;
            routine = StartCoroutine(FlickerAtFeed(2, flow.night2DistanceFirst, 3));
        }
        else if (night2Stage == 1 && night2LeftFigureForCamera2)
        {
            night2Stage = 2;
            routine = StartCoroutine(FlickerAtFeed(2, flow.night2DistanceRevisit, 3));
        }
        else if (night2Stage == 2 && night2VisitedCamera1AfterMove)
        {
            night2Stage = 3;
            if (cctv) cctv.Glitch(0.55f, 0.9f);
            flow.PlayStaticCue();
        }
    }

    void HandleNight3Feed(int oldFeed, int feed)
    {
        if (night3Stage == 0 && oldFeed < 0 && feed == 0)
        {
            night3Stage = 1;
        }
        else if (night3Stage == 2 && oldFeed < 0 && feed == 0)
        {
            night3Stage = 3;
        }
        else if (night3Stage == 3 && feed == 2)
        {
            night3Stage = 4;
            routine = StartCoroutine(Night3BackFeedScare(2));
        }
    }

    IEnumerator FlickerAtFeed(int feed, float distance, int flickers)
    {
        if (!entity || !cctv || cctv.feeds == null || feed < 0
            || feed >= cctv.feeds.Length || !cctv.feeds[feed].camera)
            yield break;

        cctv.Glitch(0.35f, 0.75f);

        for (int i = 0; i < flickers; i++)
        {
            float distanceOffset = i % 2 == 0 ? -0.4f : 0.4f;
            float sideOffset = i % 2 == 0 ? -0.2f : 0.2f;
            flow.PlaceFigure(entity, feed, Mathf.Max(0.5f, distance + distanceOffset), sideOffset);
            entity.SetActive(true);
            yield return new WaitForSeconds(Random.Range(0.12f, 0.2f));
            entity.SetActive(false);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
        }

        flow.PlaceFigure(entity, feed, distance, 0f);
        entity.SetActive(true);
    }

    IEnumerator Night3BackFeedScare(int feed)
    {
        if (!entity || !cctv || cctv.feeds == null || feed < 0
            || feed >= cctv.feeds.Length || !cctv.feeds[feed].camera)
            yield break;

        while (cctv.GlobalSignalLossActive) yield return null;

        GameObject firstSpotObject = GameObject.Find("belakang1");
        GameObject jumpscareSpotObject = GameObject.Find("belakang2");
        if (!firstSpotObject || !jumpscareSpotObject)
        {
            Debug.LogError("Night 3 CCTV scare requires spawn points named 'belakang1' and 'belakang2'.", flow);
            yield break;
        }

        Transform firstSpot = firstSpotObject.transform;
        Transform jumpscareSpot = jumpscareSpotObject.transform;
        entity.transform.SetPositionAndRotation(firstSpot.position, firstSpot.rotation);
        entity.SetActive(true);
        yield return new WaitForSeconds(1.4f);

        cctv.Glitch(0.2f, 0.6f);
        entity.SetActive(false);
        yield return new WaitForSeconds(0.45f);

        Vector3 approachStart = firstSpot.position;
        Quaternion approachStartRotation = firstSpot.rotation;
        Vector3 approachTarget = jumpscareSpot.position;
        Quaternion approachTargetRotation = jumpscareSpot.rotation;
        entity.transform.SetPositionAndRotation(approachStart, approachStartRotation);
        entity.SetActive(true);
        flow.PlayJumpscareSfx();
        const float approachDuration = 0.1f;
        float approachElapsed = 0f;
        while (approachElapsed < approachDuration)
        {
            float t = Mathf.Clamp01(approachElapsed / approachDuration);
            float easedT = t * t;
            entity.transform.SetPositionAndRotation(
                Vector3.Lerp(approachStart, approachTarget, easedT),
                Quaternion.Slerp(approachStartRotation, approachTargetRotation, easedT));
            approachElapsed += Time.deltaTime;
            yield return null;
        }
        entity.transform.SetPositionAndRotation(approachTarget, approachTargetRotation);

        for (float t = 0f; t < 1.1f; t += 0.15f)
        {
            cctv.Glitch(0.15f, Random.Range(0.4f, 1f));
            yield return new WaitForSeconds(0.15f);
        }

        entity.SetActive(false);
        cctv.TriggerGlobalSignalLoss(1.5f);
        night3Stage = 5;
        yield return new WaitForSecondsRealtime(0.8f);
        if (cctv.IsOpen)
            cctv.Close();
    }

    void ShowAt(Vector3 position, Vector3 lookAt)
    {
        if (!entity) return;
        Vector3 direction = lookAt - position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.01f)
        {
            float yaw = Quaternion.LookRotation(direction.normalized, Vector3.up).eulerAngles.y;
            Vector3 current = entity.transform.eulerAngles;
            entity.transform.rotation = Quaternion.Euler(current.x, yaw, current.z);
        }
        entity.transform.position = position;
        entity.SetActive(true);
    }

    void PlaceOnGround(ref Vector3 position)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            position + Vector3.up * 3f,
            Vector3.down,
            20f,
            ~0,
            QueryTriggerInteraction.Ignore);
        float groundY = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (entity && hit.collider.transform.IsChildOf(entity.transform)) continue;
            if (hit.normal.y < 0.5f) continue;
            if (hit.point.y < groundY) groundY = hit.point.y;
        }
        if (groundY < float.MaxValue)
            position.y = groundY;
    }

    Vector3 PlayerPosition()
    {
        return flow.player ? flow.player.transform.position : Vector3.zero;
    }

    void StopRoutine()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }

    void HideEntity()
    {
        if (entity) entity.SetActive(false);
    }
}
