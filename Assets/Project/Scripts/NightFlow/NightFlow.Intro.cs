using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    IEnumerator Night1Intro()
    {
        if (GameState.Night == 1 && fog) fog.StartFog();
        if (player) player.enabled = false;
        yield return new WaitForSeconds(introBlackHold);
        yield return StartCoroutine(TitleCard(1));
        if (InnerMonologue.Instance) InnerMonologue.Instance.Show("night.shift1");
        yield return StartCoroutine(Fade(1f, 0f, screenFade));
        if (player) player.enabled = true;
        StartGameplayMusic();

        doorOpenedSeen = false;
        ObjectiveBar.Set(() => Loc.T("ark.obj.enter"));
        while (!PlayerInside())
        {
            TrackDoor();
            yield return null;
        }

        if (!chair)
        {
            Debug.LogError("NightFlow requires a ChairInteract to show the kiosk preparation objective.", this);
            yield break;
        }

        TrackDoor();
        chair.sitGate = PrepDone;
        string previousPrepText = null;
        while (!chair.IsSitting)
        {
            TrackDoor();
            string prepText = PrepText();
            if (prepText != previousPrepText)
            {
                ObjectiveBar.Set(() => PrepText());
                previousPrepText = prepText;
            }
            yield return null;
        }
        ObjectiveBar.Hide();
    }

    IEnumerator ResumeNightIntro()
    {
        busy = true;
        if (player) player.enabled = false;
        GameState.MarkNightStartOnce();
        yield return null;

        if (entranceDoor) entranceDoor.MoveTo(0f, 0.01f);
        if (ceilingSwitch) ceilingSwitch.SetOn(true);

        ResetCctvTracking();

        yield return StartCoroutine(TitleCard(GameState.Night));
        if (InnerMonologue.Instance)
        {
            string line = GameState.Night switch
            {
                2 => "night.shift2",
                3 => "night.shift3",
                _ => "night.shiftAgain"
            };
            InnerMonologue.Instance.Show(line);
        }

        if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
        if (player) player.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yield return StartCoroutine(Fade(1f, 0f, screenFade));
        StartGameplayMusic();
        busy = false;
    }

    void TrackDoor()
    {
        if (entranceDoor && entranceDoor.IsOpen) doorOpenedSeen = true;
    }

    bool PlayerInside() => doorOpenedSeen;

    bool DoorClosed() => doorOpenedSeen && entranceDoor && !entranceDoor.IsOpen;

    bool LightOn() => ceilingSwitch && ceilingSwitch.IsOn;

    bool PrepDone() => DoorClosed() && LightOn();

    static string Check(bool ok, string text) => (ok ? "<color=#7FD18F>[x]</color> " : "[ ] ") + text;

    string PrepText()
    {
        return Loc.T("ark.obj.prepare") + "\n"
            + Check(DoorClosed(), Loc.T("ark.obj.closeDoor")) + "\n"
            + Check(LightOn(), Loc.T("ark.obj.lightOn")) + "\n"
            + Check(chair && chair.IsSitting, Loc.T("ark.obj.sit"));
    }
}
