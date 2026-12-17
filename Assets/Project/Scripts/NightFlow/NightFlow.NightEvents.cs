using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    int night2ObjectiveStage;
    public int Night2ObjectiveStage => night2ObjectiveStage;

    public IEnumerator PreCallSequence(int night)
    {
        ResetCctvTracking();
        if (cctv) cctv.SetClock(nightClockHour[Mathf.Clamp(night - 1, 0, nightClockHour.Length - 1)]);

        if (night == 3 && fog) fog.StartFog();

        if (night == 2)
        {
            SetNight2ObjectiveStage(2);
            yield break;
        }
        ObjectiveBar.Hide();
    }

    public void SetNight2ObjectiveStage(int stage, string detail = null)
    {
        if (GameState.Night != 2) return;
        night2ObjectiveStage = Mathf.Clamp(stage, 0, 15);
        if (night2ObjectiveStage == 10)
        {
            ObjectiveBar.Hide();
            return;
        }
        ObjectiveBar.Set(() => Night2ObjectiveText(detail));
    }

    string Night2ObjectiveText(string detail)
    {
        string key = night2ObjectiveStage switch
        {
            0 => "ark.obj.enter",
            1 => "ark.obj.sit",
            2 => "ark.obj.answer",
            3 => "ark.obj.goOffice",
            4 => "ark.obj.backKiosk",
            5 => "ark.obj.sit",
            6 => "obj.work",
            7 => "night2.obj.exitKiosk",
            8 => "ark.obj.backDesk",
            9 => "ark.obj.closeDoor",
            11 => "ark.obj.standUp",
            12 => "night2.obj.openDoor",
            13 => "night2.obj.goDoor",
            14 => "night2.obj.sendPackage",
            15 => "night2.obj.continueWorking",
            _ => "ark.obj.backKiosk"
        };
        string text = Loc.T(key);
        return string.IsNullOrWhiteSpace(detail) ? text : text + "\n" + detail;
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
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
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
        ObjectiveBar.MarkCurrentDone();
        yield return new WaitForSeconds(0.5f);
        if (phone) phone.SetWalking(false);
        ObjectiveBar.Hide();
    }
}
