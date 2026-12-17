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

        if (entranceDoor)
        {
            bool ajar = GameState.Night == 2 && GameState.Shield == 1;
            Debug.Log($"[DoorDebug] awal night={GameState.Night} shield={GameState.Shield} ajar={ajar}");
            entranceDoor.MoveTo(ajar ? shield1DoorAngle : 0f, 0.01f);
        }
        if (ceilingSwitch) ceilingSwitch.SetOn(true);

        ResetCctvTracking();

        yield return StartCoroutine(TitleCard(GameState.Night));
        if (GameState.Night == 3)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            yield return StartCoroutine(Fade(1f, 0f, screenFade));
            if (entranceDoor && GameState.Shield == 1)
            {
                Debug.Log($"[DoorDebug] setelah fade open={entranceDoor.IsOpen} closed={entranceDoor.IsClosed} moving={entranceDoor.IsMoving}");
                if (entranceDoor.IsClosed && !entranceDoor.IsMoving)
                    entranceDoor.MoveTo(shield1DoorAngle, 0.01f);
            }
            if (InnerMonologue.Instance)
                yield return StartCoroutine(ShowNight3IntroMonologue());
            if (player) player.enabled = true;
            StartGameplayMusic();

            if (!chair)
            {
                Debug.LogError("NightFlow requires a ChairInteract for the Night 3 start objective.", this);
                busy = false;
                yield break;
            }

            ObjectiveBar.Set(() => Loc.T("night3.objective.sitWork"));
            yield return new WaitUntil(() => chair.IsSitting);
        }
        else if (GameState.Night == 2)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            yield return StartCoroutine(Fade(1f, 0f, screenFade));
            if (entranceDoor && GameState.Shield == 1)
            {
                Debug.Log($"[DoorDebug] setelah fade open={entranceDoor.IsOpen} closed={entranceDoor.IsClosed} moving={entranceDoor.IsMoving}");
                if (entranceDoor.IsClosed && !entranceDoor.IsMoving)
                    entranceDoor.MoveTo(shield1DoorAngle, 0.01f);
            }
            if (InnerMonologue.Instance)
            {
                if (GameState.Shield == 1)
                    yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(
                        "night2.shield1.1",
                        "night2.shield1.2"));
                else
                    yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(
                        "night2.intro.1",
                        "night2.intro.2",
                        "night2.intro.3"));
            }

            if (ConsumeNight2DebugSkip())
            {
                busy = false;
                yield break;
            }

            if (!chair)
            {
                Debug.LogError("NightFlow requires a ChairInteract for the Night 2 start objective.", this);
                busy = false;
                yield break;
            }

            if (player) player.enabled = true;
            if (HUDManager.Instance) HUDManager.Instance.ShowExplore();
            doorOpenedSeen = false;

            if (entranceDoor)
            {
                if (GameState.Shield == 1)
                {
                    if (entranceDoor.IsClosed && !entranceDoor.IsMoving)
                        entranceDoor.MoveTo(shield1DoorAngle, 0.01f);
                    yield return null;
                    Debug.Log($"[DoorDebug] sebelum objective open={entranceDoor.IsOpen} closed={entranceDoor.IsClosed} moving={entranceDoor.IsMoving}");
                    SetNight2ObjectiveStage(9);
                    while (!entranceDoor.IsClosed && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);

                    SetNight2ObjectiveStage(12);
                    while (!(entranceDoor.IsOpen && !entranceDoor.IsMoving && PlayerInside()) && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);

                    SetNight2ObjectiveStage(9);
                    while (!entranceDoor.IsClosed && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);
                }
                else
                {
                    SetNight2ObjectiveStage(0);
                    while (!PlayerInside() && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);

                    SetNight2ObjectiveStage(12);
                    while (!(entranceDoor.IsOpen && !entranceDoor.IsMoving) && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);

                    SetNight2ObjectiveStage(9);
                    while (!entranceDoor.IsClosed && !debugSkipNight2Startup)
                    {
                        TrackDoor();
                        yield return null;
                    }
                    ObjectiveBar.MarkCurrentDone();
                    yield return new WaitForSeconds(0.5f);
                }
            }

            if (ConsumeNight2DebugSkip())
            {
                busy = false;
                yield break;
            }

            SetNight2ObjectiveStage(1);
            yield return new WaitUntil(() => chair.IsSitting || debugSkipNight2Startup);
            if (ConsumeNight2DebugSkip())
            {
                busy = false;
                yield break;
            }
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);
            SetNight2ObjectiveStage(2);
            if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
        }
        else
        {
            if (InnerMonologue.Instance)
            {
                string line = GameState.Night switch
                {
                    2 => "night.shift2",
                    _ => "night.shiftAgain"
                };
                InnerMonologue.Instance.Show(line);
            }
            if (HUDManager.Instance) HUDManager.Instance.ShowSeated();
            if (player) player.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            yield return StartCoroutine(Fade(1f, 0f, screenFade));
            if (entranceDoor && GameState.Shield == 1)
            {
                Debug.Log($"[DoorDebug] setelah fade open={entranceDoor.IsOpen} closed={entranceDoor.IsClosed} moving={entranceDoor.IsMoving}");
                if (entranceDoor.IsClosed && !entranceDoor.IsMoving)
                    entranceDoor.MoveTo(shield1DoorAngle, 0.01f);
            }
        }
        if (GameState.Night != 3) StartGameplayMusic();
        busy = false;
    }

    void EnsureNight3WorkSystems()
    {
        if (!cctv || !cctv.computer)
        {
            Debug.LogError("NightFlow requires a CCTV computer target for the Night 3 work sequence.", this);
            return;
        }

        Transform cameraPoint = cctv.computer.Find("WorkCameraPoint");
        if (!cameraPoint)
        {
            GameObject cameraPointObject = new GameObject("WorkCameraPoint");
            cameraPoint = cameraPointObject.transform;
            cameraPoint.SetParent(cctv.computer, false);
            cameraPoint.localPosition = new Vector3(0.232f, -1.577f, 0.259f);
            cameraPoint.localRotation = new Quaternion(-0.0069301235f, -0.77461255f, -0.6323725f, -0.0056859073f);
        }

        ComputerInteract computerWork = ComputerInteract.Instance;
        if (!computerWork)
        {
            GameObject workObject = new GameObject("Night3ComputerWork");
            computerWork = workObject.AddComponent<ComputerInteract>();
        }

        if (!CameraTransition.Instance)
            computerWork.gameObject.AddComponent<CameraTransition>();
        computerWork.ConfigureNight3(cameraPoint, night3KeyboardClip, night3KeyboardVolume);
    }

    IEnumerator ShowNight3IntroMonologue()
    {
        yield return StartCoroutine(InnerMonologue.Instance.ShowIntroKeysAndWait(
            "night3.intro.1",
            "night3.intro.2",
            "night3.intro.3",
            "night3.intro.4"));
    }

    public IEnumerator Night3PostWorkSequence()
    {
        if (GameState.Night != 3) yield break;

        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait("night3.workDone"));

        if (!cctv || !director)
        {
            Debug.LogError("NightFlow requires CCTV and CctvAnomalyDirector for the Night 3 CCTV objective.", this);
            yield break;
        }

        if (ComputerInteract.Instance)
            ComputerInteract.Instance.UnlockNight3Cctv();
        ObjectiveBar.Set(() => CheckCctvText());
        yield return new WaitUntil(() => director.Night3Stage >= 1);
        ObjectiveBar.Hide();
        yield return new WaitUntil(() => !cctv.IsOpen);
        if (ComputerInteract.Instance)
            ComputerInteract.Instance.LockNight3Cctv();

        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait("night3.cctv.clear"));

        yield return StartCoroutine(PlayNight3FallingSounds());

        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(
                "night3.cctv.unknown",
                "night3.cctv.sound"));

        if (ComputerInteract.Instance)
            ComputerInteract.Instance.UnlockNight3Cctv();
        ObjectiveBar.Set(() => Loc.T("night3.objective.checkAgain"));
        while (director.Night3Stage < 5)
        {
            yield return new WaitUntil(() => cctv.IsOpen);
            ObjectiveBar.Hide();
            yield return new WaitUntil(() => director.Night3Stage >= 5 || !cctv.IsOpen);
            if (director.Night3Stage < 5)
                ObjectiveBar.Set(() => Loc.T("night3.objective.checkAgain"));
        }

        yield return new WaitUntil(() => !cctv.IsOpen);
        if (ComputerInteract.Instance)
            ComputerInteract.Instance.LockNight3Cctv();
        ObjectiveBar.Hide();

        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait(
                "night3.cctv.afterScare.1",
                "night3.cctv.afterScare.2"));

        GameObject backSpot = GameObject.Find("belakang1");
        Transform kioskReturnPoint = chair ? chair.transform : cctv.computer;
        ComputerInteract computerWork = ComputerInteract.Instance;
        if (!player || !backSpot || !chair || !kioskReturnPoint || !computerWork)
        {
            Debug.LogError(
                "Night 3 requires the player, spawn point 'belakang1', kiosk chair/computer, and ComputerInteract for the return sequence.",
                this);
            yield break;
        }

        if (chair.IsSitting)
        {
            ObjectiveBar.Set(() => Loc.T("ark.obj.standUp"));
            yield return new WaitUntil(() =>
                Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);
            chair.StandUp();
            yield return new WaitUntil(() => chair.StandUpAnimationComplete);
            ObjectiveBar.MarkCurrentDone();
            yield return new WaitForSeconds(0.5f);
        }

        if (PhoneCallManager.Instance)
            PhoneCallManager.Instance.SetWalking(true);

        ObjectiveBar.Set(() => Loc.T("night3.objective.checkBack"));
        yield return new WaitUntil(() => IsPlayerNear(backSpot.transform, 4f));

        if (InnerMonologue.Instance)
            yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait("night3.back.noAnomaly"));

        ObjectiveBar.Set(() => Loc.T("ark.obj.backKiosk"));
        yield return new WaitUntil(() => IsPlayerNear(kioskReturnPoint, 5f));

        ObjectiveBar.Set(() => Loc.T("night3.objective.sitWork"));
        computerWork.UnlockNight3WorkAgain();
        yield return new WaitUntil(() => computerWork.WorkDone);
        computerWork.LockNight3WorkAgain();
        ObjectiveBar.Hide();
    }

    public IEnumerator PlayNight3VictoryEnding()
    {
        if (GameState.Night != 3)
            yield break;

        if (!player || !chair || !entranceDoor || !director)
        {
            Debug.LogError(
                "Night 3 victory ending requires the player, chair, entrance door, and anomaly director.",
                this);
            yield break;
        }

        if (chair.IsSitting)
        {
            chair.StandUp();
            yield return new WaitUntil(() => chair.StandUpAnimationComplete);
        }

        if (PhoneCallManager.Instance)
            PhoneCallManager.Instance.SetWalking(true);

        CharacterController controller = player.GetComponent<CharacterController>();
        if (!controller)
        {
            Debug.LogError("Night 3 victory ending requires a CharacterController on the player.", player);
            yield break;
        }

        controller.enabled = true;
        player.enabled = false;
        DoorInteract doorInteraction = player.GetComponent<DoorInteract>();
        if (doorInteraction)
            doorInteraction.enabled = false;
        player.ResetToStandingView();

        Animator animator = player.anim ? player.anim : player.GetComponentInChildren<Animator>();
        Vector3 exitForward = player.transform.forward;
        exitForward.y = 0f;
        if (exitForward.sqrMagnitude < 0.001f)
            exitForward = entranceDoor.transform.forward;
        exitForward.y = 0f;
        exitForward = exitForward.sqrMagnitude < 0.001f
            ? Vector3.forward
            : exitForward.normalized;

        Vector3 outsidePosition = player.transform.position + exitForward * 7f;
        yield return StartCoroutine(
            WalkPlayerTo(outsidePosition, controller, animator, 1.8f));

        yield return StartCoroutine(
            TurnPlayerTo(Quaternion.AngleAxis(55f, Vector3.up) * exitForward, 0.7f));
        yield return new WaitForSeconds(0.45f);
        yield return StartCoroutine(
            TurnPlayerTo(Quaternion.AngleAxis(-55f, Vector3.up) * exitForward, 0.8f));
        yield return new WaitForSeconds(0.5f);

        Vector3 left = Quaternion.AngleAxis(-90f, Vector3.up) * exitForward;
        Vector3 figurePosition = player.transform.position + exitForward * 1.5f + left * 7.5f;
        Transform figure = director.ShowWinFigure(figurePosition, player.transform.position);
        if (!figure)
            yield break;

        Vector3 toFigure = figure.position - player.transform.position;
        toFigure.y = 0f;
        if (toFigure.sqrMagnitude > 0.01f)
        {
            Vector3 stopPosition = figure.position - toFigure.normalized * 3.25f;
            yield return StartCoroutine(
                WalkPlayerTo(stopPosition, controller, animator, 1.6f));
            yield return StartCoroutine(
                TurnPlayerTo(figure.position - player.transform.position, 0.45f));
        }

        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator WalkPlayerTo(
        Vector3 target,
        CharacterController controller,
        Animator animator,
        float speed)
    {
        const float maxDuration = 12f;
        const float stopDistance = 0.15f;
        float elapsed = 0f;
        float stalled = 0f;
        float previousDistance = float.MaxValue;

        while (elapsed < maxDuration)
        {
            Vector3 direction = target - player.transform.position;
            direction.y = 0f;
            float distance = direction.magnitude;
            if (distance <= stopDistance)
                break;

            direction /= distance;
            Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
            player.transform.rotation = Quaternion.RotateTowards(
                player.transform.rotation,
                facing,
                180f * Time.deltaTime);
            if (animator)
                animator.SetFloat("Speed", speed);
            controller.SimpleMove(direction * speed);

            stalled = distance >= previousDistance - 0.002f
                ? stalled + Time.deltaTime
                : 0f;
            if (stalled >= 1f)
            {
                Debug.LogWarning("Night 3 victory walk was blocked before reaching its target.", this);
                break;
            }

            previousDistance = distance;
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (animator)
            animator.SetFloat("Speed", 0f);
    }

    IEnumerator TurnPlayerTo(Vector3 targetForward, float duration)
    {
        targetForward.y = 0f;
        if (targetForward.sqrMagnitude < 0.001f)
            yield break;

        Quaternion start = player.transform.rotation;
        Quaternion target = Quaternion.LookRotation(targetForward.normalized, Vector3.up);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            player.transform.rotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            elapsed += Time.deltaTime;
            yield return null;
        }

        player.transform.rotation = target;
    }

    bool IsPlayerNear(Transform target, float radius)
    {
        if (!player || !target)
            return false;

        Vector3 playerPosition = player.transform.position;
        Vector3 targetPosition = target.position;
        float x = playerPosition.x - targetPosition.x;
        float z = playerPosition.z - targetPosition.z;
        return x * x + z * z <= radius * radius;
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
