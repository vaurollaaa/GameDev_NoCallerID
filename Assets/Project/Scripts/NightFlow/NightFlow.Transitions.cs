using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    public IEnumerator NightTransition(int finishedNight)
    {
        if (finishedNight != GameState.Night)
        {
            Debug.LogError($"NightFlow cannot transition from night {finishedNight}; current night is {GameState.Night}.");
            yield break;
        }

        int requiredCalls = GameState.FirstCallIndex + GameState.CallCount;
        if (!GameState.CallsCompletedThrough(requiredCalls))
        {
            Debug.LogError($"NightFlow cannot leave night {finishedNight} before all {GameState.CallCount} calls are recorded.");
            yield break;
        }

        busy = true;

        yield return StartCoroutine(NightOutro(finishedNight));

        if (fog) fog.StopFog();
        EnsureOverlay(0f);
        ObjectiveBar.Hide();

        if (player) player.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (finishedNight == 2)
        {
            Play(knockClip);
            yield return new WaitForSeconds(1.6f);
        }

        yield return StartCoroutine(Fade(0f, 1f, screenFade));
        if (HUDManager.Instance && HUDManager.Instance.hudSeated)
            HUDManager.Instance.hudSeated.SetActive(false);

        ResultData.CaptureNight(finishedNight);
        GameState.NextNight();
        GameState.ResumeNextNight = true;
        GameState.SaveProgress();
        SceneLoader.Load(ResultData.ResultSceneName);
    }

    IEnumerator Fade(float from, float to, float time)
    {
        EnsureOverlay(from);
        yield return StartCoroutine(Tween(blackObj, from, to, time, "OnBlackT", iTween.EaseType.easeInOutQuad));
    }

    IEnumerator Tween(GameObject target, float from, float to, float time, string method, iTween.EaseType ease)
    {
        iTween.Stop(target);
        iTween.ValueTo(target, iTween.Hash(
            "from", from, "to", to, "time", time,
            "easetype", ease,
            "onupdate", method, "onupdatetarget", gameObject));
        yield return new WaitForSeconds(time);
    }
}
