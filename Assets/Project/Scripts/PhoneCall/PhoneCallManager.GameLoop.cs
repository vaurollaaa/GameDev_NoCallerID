using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class PhoneCallManager : MonoBehaviour
{
    void AddPoints(int delta)
    {
        score = Mathf.Max(0, score + delta);
        if (HUDManager.Instance != null) HUDManager.Instance.SetScore(score);
        if (delta > 0 && dread) dread.Good();
    }

    IEnumerator WaitCctvClosed()
    {
        while (CCTVSystem.Instance != null && CCTVSystem.Instance.IsOpen)
        {
            yield return null;
            if (!CCTVSystem.Instance.IsOpen) yield return new WaitForSeconds(afterCctvDelay);
        }
    }

    IEnumerator WaitWorkFinished()
    {
        while (ComputerInteract.Instance != null && ComputerInteract.Instance.IsWorking)
            yield return null;
    }

    public void BeginGame()
    {
        if (callsEnabled && !ValidateCallConfiguration())
            return;

        StopAllCoroutines();
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;
        GameState.MarkNightStartOnce();
        if (env) env.SetShield(shields, 0f);
        if (HUDManager.Instance != null)
            HUDManager.Instance.ShowSeated();
        if (callsEnabled) StartCoroutine(GameLoop());
    }

    public void SetWalking(bool walking)
    {
        foreach (var m in disableWhileSeated) if (m) m.enabled = walking;
        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>Stops an active call sequence before a Night 2 debug teleport.</summary>
    public void CancelForNight2Debug()
    {
        if (GameState.Night != 2) return;

        StopAllCoroutines();
        if (ringAudio) ringAudio.Stop();
        ringing = false;
        answered = false;
        choosing = false;
        currentCall = -1;

        if (panelCall) panelCall.SetActive(false);
        if (btnContinue) btnContinue.gameObject.SetActive(false);
        if (tipText) tipText.gameObject.SetActive(false);
        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void EnsureSeatedAtDesk()
    {
        ChairInteract chair = FindAnyObjectByType<ChairInteract>();
        if (chair && !chair.IsSitting) chair.ForceSit();
    }

    [ContextMenu("Test BeginGame")]
    void TestBegin() => BeginGame();

    IEnumerator GameLoop()
    {
        if (!ValidateCallConfiguration())
            yield break;

        while (true)
        {

            while (NightFlow.Instance != null && NightFlow.Instance.Busy) yield return null;

            GameState.MarkNightStartOnce();
            if (NightFlow.Instance != null)
                yield return StartCoroutine(NightFlow.Instance.PreCallSequence(GameState.Night));

            int first = GameState.FirstCallIndex;
            int last = first + GameState.CallCount;
            if (last > calls.Length)
            {
                Debug.LogError($"PhoneCallManager: night {GameState.Night} requires calls {first + 1}-{last}, but only {calls.Length} are configured.", this);
                yield break;
            }

            for (int i = first; i < last; i++)
            {
                ComputerInteract computerWork = ComputerInteract.Instance;
                if (computerWork != null)
                {
                    yield return StartCoroutine(computerWork.RequireWork(i - first));
                    if (GameState.Night == 3 && computerWork.WorkDone && NightFlow.Instance != null)
                        yield return StartCoroutine(NightFlow.Instance.Night3PostWorkSequence());
                }

                yield return new WaitForSeconds(i == first ? firstCallDelay : betweenCallDelay);
                yield return StartCoroutine(WaitCctvClosed());
                yield return StartCoroutine(WaitWorkFinished());
                yield return StartCoroutine(RingUntilAnswered());
                if (GameState.Night == 2 && NightFlow.Instance)
                    NightFlow.Instance.SetNight2ObjectiveStage(2);

                int shieldsBefore = shields;
                yield return StartCoroutine(RunCall(i));

                // Night 2 has one opening call. The expedition and its follow-up
                // sequence are the rest of this night, so never begin another call.
                if (GameState.Night == 2 && GameState.ExpeditionDone)
                    yield break;

                if (env && shields > 0 && shields != shieldsBefore)
                    env.SetShield(shields);

                if (shields <= 0)
                {
                    if (env) yield return StartCoroutine(env.PlayLose());
                    ShowResultSafely(false);
                    if (GameState.Night == 1) GameState.ExpeditionDone = false;
                    GameState.RegisterDream();
                    GameState.SaveProgress();
                    yield break;
                }
            }

            if (!GameState.CallsCompletedThrough(last))
            {
                Debug.LogError($"PhoneCallManager: night {GameState.Night} ended without recording every required call.", this);
                yield break;
            }

            if (GameState.IsLastNight) break;

            if (NightFlow.Instance != null)
            {
                yield return StartCoroutine(NightFlow.Instance.NightTransition(GameState.Night));
                yield break;
            }
            else
            {
                GameState.NextNight();
                GameState.ResumeNextNight = true;
                GameState.SaveProgress();
                yield return new WaitForSeconds(1f);
                SceneLoader.LoadNight(GameState.Night);
                yield break;
            }
        }

        if (env) yield return StartCoroutine(env.PlayWin());
        ShowResultSafely(true);
    }

    bool ValidateCallConfiguration()
    {
        int required = GameState.TotalCallCount;
        if (calls == null || calls.Length < required)
        {
            Debug.LogError($"PhoneCallManager requires {required} configured calls for the full game; found {(calls == null ? 0 : calls.Length)}.", this);
            return false;
        }

        for (int i = 0; i < required; i++)
        {
            if (calls[i] != null) continue;
            Debug.LogError($"PhoneCallManager: call entry {i} is not configured.", this);
            return false;
        }

        return true;
    }

    void ShowResultSafely(bool win)
    {
        ObjectiveBar.Hide();
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        foreach (var m in disableWhileSeated) if (m) m.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (HUDManager.Instance != null && HUDManager.Instance.hudSeated)
            HUDManager.Instance.hudSeated.SetActive(false);
        ResultData.CaptureEnd(win, score, win ? shields : 0, lastTip, history);
        if (win) GameState.NewGame();
        SceneLoader.Load(ResultData.ResultSceneName);
    }
}
