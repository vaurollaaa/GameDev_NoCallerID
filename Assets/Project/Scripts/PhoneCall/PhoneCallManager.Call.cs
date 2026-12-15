using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class PhoneCallManager : MonoBehaviour
{
    IEnumerator RunCall(int index)
    {
        CallData call = calls[index];
        currentCall = index;
        foreach (var m in disableDuringCall) if (m) m.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Vector3 camPos = cam.transform.position;
        Quaternion camRot = cam.transform.rotation;

        yield return StartCoroutine(MoveCamera(phoneViewPoint.position, phoneViewPoint.rotation, 0.6f));

        ResetButtons();
        if (panelCall)
        {
            CanvasGroup panelGroup = panelCall.GetComponent<CanvasGroup>();
            if (panelGroup)
            {
                panelGroup.alpha = 1f;
                panelGroup.interactable = true;
                panelGroup.blocksRaycasts = true;
            }
        }
        if (btnGive) btnGive.interactable = true;
        if (btnVerify) btnVerify.interactable = true;
        if (btnClose) btnClose.interactable = true;
        SetButtonLabels(index);
        callerText.text = CallerLabel(index);
        tipText.gameObject.SetActive(false);
        btnContinue.gameObject.SetActive(false);
        panelCall.SetActive(true);
        redFlags.Begin(CallText(index, "dialog", call.dialog));
        if (index == 0 && NightFlow.Instance != null)
            NightFlow.Instance.ShowBanner(
                () => Loc.T("notebook.title"),
                () => Loc.T("ark.banner.notebookBody", Notebook.Resi), 3.5f);

        choice = -1;
        continuePressed = false;
        choosing = true;
        yield return new WaitUntil(() => choice >= 0);
        choosing = false;
        redFlags.End(true);

        if (choice == 1) yield return StartCoroutine(PlayVerification(index, call));
        else yield return StartCoroutine(ShowCallerResponse(index));

        bool correct = choice == 0 ? call.giveIsCorrect
                     : choice == 1 ? call.verifyIsCorrect
                     : call.closeIsCorrect;

        Button chosen = choice == 0 ? btnGive : choice == 1 ? btnVerify : btnClose;
        chosen.image.color = correct ? new Color(0.2f, 0.75f, 0.3f) : new Color(0.85f, 0.2f, 0.2f);
        if (dread)
        {
            if (correct) dread.Good();
            else dread.Bad(cam, env ? env.heartbeat : null);
        }

        if (correct)
        {
            score += 10;
            GameState.Correct++;
        }
        else
            shields = Mathf.Max(0, shields - 1);

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetScore(score);
            HUDManager.Instance.SetShields(shields);
        }
        if (env) env.SetHorrorAudio(shields);

        lastTip = TipFor(index, choice, correct);
        history.Add(new CallRecord
        {
            index = index,
            correct = correct,
            flagsFound = redFlags.Found,
            flagsTotal = redFlags.Total
        });
        if (tipText) tipText.text = TipWithFlags(lastTip);
        if (tipText) tipText.gameObject.SetActive(true);
        if (btnContinue) btnContinue.gameObject.SetActive(true);

        yield return new WaitUntil(() => continuePressed);

        panelCall.SetActive(false);
        currentCall = -1;
        yield return StartCoroutine(MoveCamera(camPos, camRot, 0.6f));

        foreach (var m in disableDuringCall) if (m) m.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        bool startExpedition = ExpeditionNext(index) && shields > 0;
        if (startExpedition && GameState.Night == 2)
        {
            if (InnerMonologue.Instance)
                yield return StartCoroutine(InnerMonologue.Instance.ShowKeysAndWait("night2.packageRemember"));
            if (NightFlow.Instance)
                NightFlow.Instance.SetNight2ObjectiveStage(3);
        }

        if (startExpedition)
        {
            foreach (var m in disableWhileSeated) if (m) m.enabled = true;
            yield return StartCoroutine(ExpeditionQuest.Instance.Run());
            foreach (var m in disableWhileSeated) if (m) m.enabled = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    bool ExpeditionNext(int index)
    {
        if (ExpeditionQuest.Instance == null) return false;
        if (GameState.Night == 2)
            return index == GameState.FirstCallIndex;
        return index == 0 && !GameState.ExpeditionDone;
    }

    IEnumerator PlayVerification(int index, CallData call)
    {
        Color normalColor = dialogText.color;
        dialogText.color = VerifyTextColor;

        string dialing = CallText(index, "dial", null);
        if (string.IsNullOrEmpty(dialing))
            dialing = call.verifyIsCorrect && IsLegitCaller(call)
                ? Loc.T("verify.checkCustomer")
                : Loc.T("verify.dialOfficial", OfficialNumber);

        for (float t = 0f; t < VerifyDialSeconds; t += Time.deltaTime)
        {
            int dots = 1 + (int)(t * 3f) % 3;
            dialogText.text = dialing + new string('.', dots);
            yield return null;
        }

        string result = CallText(index, "verifyResult", null);
        dialogText.text = string.IsNullOrEmpty(result) ? VerificationResult(call) : result;
        dialogText.color = normalColor;
    }

    IEnumerator ShowCallerResponse(int index)
    {
        string response = CallText(index, choice == 0 ? "respGive" : "respClose", "");
        if (string.IsNullOrEmpty(response)) yield break;

        Color normalColor = dialogText.color;
        dialogText.color = VerifyTextColor;
        dialogText.text = response;
        yield return new WaitForSeconds(2f);
        dialogText.color = normalColor;
    }

    static bool IsLegitCaller(CallData call) => call.giveIsCorrect || !call.closeIsCorrect;

    static string VerificationResult(CallData call)
    {
        if (!call.verifyIsCorrect) return Loc.T("verify.hidden");
        if (IsLegitCaller(call)) return Loc.T("verify.legit");
        return Loc.T("verify.scam");
    }

    static string Lesson(string tip)
    {
        string prefix = Loc.T("call.correctPrefix");
        if (string.IsNullOrEmpty(tip)) return "";
        return tip.StartsWith(prefix) ? tip.Substring(prefix.Length).Trim() : tip;
    }
}
