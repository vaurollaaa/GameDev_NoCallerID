using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class PhoneCallManager : MonoBehaviour
{
    void Update()
    {
        var keyboard = Keyboard.current;

        if (choosing && keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame)
                Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame)
                Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame)
                Choose(2);
        }
        else if (
            currentCall >= 0
            && tipText != null
            && tipText.gameObject.activeSelf
            && keyboard != null
        )
        {
            if (
                keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame
            )
                continuePressed = true;
        }

        if (!ringing || answered)
            return;

        bool aimed = LookingAtPhone();
        if (promptText && promptText.gameObject.activeSelf != aimed)
            promptText.gameObject.SetActive(aimed);

        if (aimed && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            answered = true;
    }

    bool LookingAtPhone()
    {
        if (!phone || !cam)
            return false;
        Renderer[] renderers = phone.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return false;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        bounds.Expand(phoneAimPadding);

        Transform view = cam.transform;
        return bounds.IntersectRay(new Ray(view.position, view.forward), out float d)
            && d <= phoneLookDistance;
    }

    IEnumerator RingUntilAnswered()
    {
        ringing = true;
        answered = false;
        if (GameState.Night == 2 && NightFlow.Instance)
            NightFlow.Instance.SetNight2ObjectiveStage(2);
        else
            ObjectiveBar.Set(() => Loc.T("ark.obj.answer"));
        ringAudio.Play();

        Quaternion startRot = phone.localRotation;
        while (!answered)
        {
            float shake = Mathf.Sin(Time.time * 70f) * 2.5f;
            phone.localRotation = startRot * Quaternion.Euler(0f, 0f, shake);
            yield return null;
        }
        phone.localRotation = startRot;

        ringing = false;
        ringAudio.Stop();
        promptText.gameObject.SetActive(false);
        ObjectiveBar.Hide();
    }

    void Choose(int c)
    {
        if (choice >= 0)
            return;
        choice = c;
    }

    void ResetButtons()
    {
        btnGive.image.color = CallButtonColor;
        btnVerify.image.color = CallButtonColor;
        btnClose.image.color = CallButtonColor;
    }

    IEnumerator MoveCamera(Vector3 pos, Quaternion rot, float duration)
    {
        Vector3 p0 = cam.transform.position;
        Quaternion r0 = cam.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.transform.position = Vector3.Lerp(p0, pos, e);
            cam.transform.rotation = Quaternion.Slerp(r0, rot, e);
            yield return null;
        }
        cam.transform.position = pos;
        cam.transform.rotation = rot;
    }
}
