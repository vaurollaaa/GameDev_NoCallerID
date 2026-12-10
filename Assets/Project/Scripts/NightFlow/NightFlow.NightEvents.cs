using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    public IEnumerator PreCallSequence(int night)
    {
        ResetCctvTracking();
        if (cctv) cctv.SetClock(nightClockHour[Mathf.Clamp(night - 1, 0, nightClockHour.Length - 1)]);

        if (night == 3 && fog) fog.StartFog();

        if (night == 2)
        {
            if (!HasCctvStorySetup()) yield break;
            yield return StartCoroutine(Night2CctvSequence());
            yield return StartCoroutine(Night2Blackout());
        }
        ObjectiveBar.Hide();
    }

    bool HasCctvStorySetup()
    {
        if (!cctv || cctv.feeds == null || cctv.feeds.Length < 3)
        {
            Debug.LogError("NightFlow's Night 2 sequence requires three configured CCTV feeds.", this);
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (cctv.feeds[i].camera) continue;
            Debug.LogError($"NightFlow's CCTV feed {i + 1} has no camera assigned.", this);
            return false;
        }

        if (director && entityCctv)
            return true;

        Debug.LogError("NightFlow requires an entity CCTV model assigned for the Night 2 sequence.", this);
        return false;
    }

    IEnumerator Night2CctvSequence()
    {
        Play(pcNotifyClip);
        Play(staticCue);
        ObjectiveBar.Set(() => CheckCctvText());
        yield return new WaitUntil(() => director.Night2Stage >= 3);

        ObjectiveBar.Set(() => ExitCctvText());
        yield return new WaitUntil(() => !cctv.IsOpen);
    }

    IEnumerator Night2Blackout()
    {
        PhoneCallManager phone = PhoneCallManager.Instance;
        yield return new WaitForSeconds(blackoutDelay);

        if (chair && chair.IsSitting)
            chair.StandUpInside();
        if (phone)
            phone.SetWalking(true);
        if (ceilingSwitch) ceilingSwitch.SetOn(false);
        if (fog) fog.StartFog();
        Play(blackoutClip);
        yield return new WaitForSeconds(0.9f);
        Play(fallClip);
        yield return new WaitForSeconds(0.8f);

        ObjectiveBar.Set(() => Loc.T("ark.obj.lightsBack"));
        yield return new WaitUntil(() => ceilingSwitch == null || ceilingSwitch.IsOn);
        if (fog) fog.StopFog();

        yield return new WaitForSeconds(0.4f);
        if (director)
        {
            director.ShowWindowShadow();
            yield return new WaitForSeconds(0.7f);
            director.HideTransientFigure();
        }

        ObjectiveBar.Set(() => Loc.T("ark.obj.backDesk"));
        yield return new WaitUntil(() => chair == null || chair.IsSitting);
        if (phone) phone.SetWalking(false);
        ObjectiveBar.Hide();
    }
}
