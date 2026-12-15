using System.Collections;
using UnityEngine;

/// <summary>Night 2 expedition officer presentation: dialogue face, motion and its three horror sounds.</summary>
public sealed class OfficerScene : MonoBehaviour
{
    [SerializeField]
    private OfficerHorrorAnimation horror;

    [SerializeField]
    private OfficerAnimController anim;

    [SerializeField]
    private OfficerFace face;

    [SerializeField]
    private OfficerLipSync lipSync;

    [Header("Sound Slots")]
    [SerializeField]
    private AudioClip creepyLaughClip;

    [SerializeField]
    private AudioClip packageMovementClip;

    [SerializeField]
    private AudioClip lowDroneAmbienceClip;

    [SerializeField]
    private AudioClip finalHorrorStingClip;

    [Header("Sound Levels")]
    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.75f;

    [SerializeField, Range(0f, 1f)]
    private float ambienceVolume = 0.2f;

    [SerializeField, Min(0.1f)]
    private float ambienceFadeSeconds = 2f;

    private AudioSource sfxSource;
    private AudioSource laughSource;
    private AudioSource ambienceSource;
    private Coroutine ambienceRoutine;
    private Coroutine finalStingRoutine;
    private Coroutine laughRoutine;

    private void Awake()
    {
        if (!horror)
            horror = GetComponent<OfficerHorrorAnimation>();
        if (!anim)
            anim = GetComponent<OfficerAnimController>();
        if (!face)
            face = GetComponent<OfficerFace>();
        if (!face)
            face = gameObject.AddComponent<OfficerFace>();
        if (!lipSync)
            lipSync = GetComponent<OfficerLipSync>();
        if (!lipSync)
            lipSync = gameObject.AddComponent<OfficerLipSync>();

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        laughSource = gameObject.AddComponent<AudioSource>();
        laughSource.playOnAwake = false;
        laughSource.spatialBlend = 0f;
        laughSource.loop = false;
        laughSource.volume = 0f;

        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.loop = true;
        ambienceSource.volume = 0f;
    }

    /// <param name="lineIndex">Zero-based index in the Night 2 sending dialogue.</param>
    public void BeginDialogueLine(int lineIndex, string text, float charDelay, bool officerSpeaking)
    {
        if (officerSpeaking && lipSync)
            lipSync.SpeakText(text, charDelay);
        else if (lipSync)
            lipSync.Stop();

        switch (lineIndex)
        {
            case 0: // "Good evening! Sending a package?"
                if (face)
                    face.SetExpression(OfficerExpression.Friendly, 0.6f);
                if (horror)
                    horror.FollowPlayer(true);
                break;

            case 4: // "Oh... it's not a person, is it?"
                if (face)
                    face.SetExpression(OfficerExpression.Fading, 1f);
                if (horror)
                    horror.HeadTilt(14f, 1.2f);
                break;

            case 6: // "We had a package that moved on its own yesterday."
                if (face)
                    face.SetExpression(OfficerExpression.Faint, 0.8f);
                break;

            case 12: // "Isn't your friend sending a package too?"
                StartAmbience(lowDroneAmbienceClip, ambienceVolume, ambienceFadeSeconds);
                if (face)
                    face.SetExpression(OfficerExpression.Smirk, 0.6f);
                if (anim)
                    anim.PlayPoint();
                if (horror)
                    horror.LookBehindPlayer(0.9f);
                if (face)
                    face.Glance(-1f, 55f, 0.5f);
                break;

            case 14: // "I must've seen someone else. Hehehe."
                if (face)
                    face.SetExpression(OfficerExpression.Wide, 0.5f);
                if (anim)
                    anim.PlayLaugh();
                PlayLaughWithFade();
                break;

            case 16: // Return to the customer-service smile.
                if (face)
                    face.SetExpression(OfficerExpression.Fading, 0.5f);
                if (horror)
                    horror.FollowPlayer(true);
                break;

            case 18: // "The sender definitely will."
                if (face)
                    face.SetExpression(OfficerExpression.Held, 0.5f);
                if (horror)
                    horror.LookDown(12f, 1f);
                break;

            case 20: // Slogan explanation. No second laugh sound.
                if (face)
                    face.SetExpression(OfficerExpression.Faint, 0.4f);
                if (horror)
                    horror.FollowPlayer(true);
                break;

            case 21: // "Don't forget to count everyone in the house."
                FadeAmbienceOut(ambienceFadeSeconds);
                if (face)
                    face.SetExpression(OfficerExpression.Neutral, 1.2f);
                break;

            case 23: // Final line: turn slowly while speaking; sting lands when it finishes.
                if (horror)
                    horror.UnfreezePose();
                if (horror)
                    horror.SlowHeadTurn(0.8f, 8f);
                if (face)
                    face.SetExpression(OfficerExpression.Creepy, 0.3f);
                break;
        }
    }

    /// <param name="lineIndex">Zero-based index in the Night 2 sending dialogue.</param>
    public void CompleteDialogueLine(int lineIndex)
    {
        if (lipSync)
            lipSync.Stop();

        // Let the package-movement sound land after its dialogue line is fully revealed.
        if (lineIndex == 6)
            PlaySfx(packageMovementClip, 0.4f);

        // Keep looking past the player through their "I came alone" reply, then face them again.
        if (lineIndex == 13)
        {
            if (face)
                face.ResetGaze(0.45f);
            if (horror)
                horror.LookAtPlayer(0.6f);
        }

        if (lineIndex == 23)
        {
            if (face)
                face.SetExpression(OfficerExpression.Creepy, 0.2f);
            if (horror)
                horror.UnfreezePose();
            if (finalStingRoutine != null)
                StopCoroutine(finalStingRoutine);
            finalStingRoutine = StartCoroutine(PlayFinalStingAndReturnAmbienceRoutine());
        }
    }

    public void EndConversation()
    {
        if (lipSync)
            lipSync.Stop();
        if (face)
        {
            face.SetExpression(OfficerExpression.Neutral, 0.5f);
            face.ResetGaze(0.3f);
        }
        if (horror)
        {
            horror.UnfreezePose();
            horror.ResetPose(0.6f);
        }
        FadeAmbienceOut(0.5f);
    }

    private void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (clip && sfxSource)
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private void PlayLaughWithFade()
    {
        if (!creepyLaughClip || !laughSource)
            return;
        if (laughRoutine != null)
            StopCoroutine(laughRoutine);
        laughRoutine = StartCoroutine(LaughFadeRoutine());
    }

    private IEnumerator LaughFadeRoutine()
    {
        laughSource.Stop();
        laughSource.clip = creepyLaughClip;
        laughSource.volume = 0f;
        laughSource.Play();

        float fadeIn = Mathf.Min(0.55f, creepyLaughClip.length * 0.4f);
        float fadeOut = Mathf.Min(0.8f, creepyLaughClip.length * 0.45f);
        float targetVolume = sfxVolume * 0.38f;
        yield return FadeLaughVolume(targetVolume, fadeIn);

        float hold = Mathf.Max(0f, creepyLaughClip.length - fadeIn - fadeOut);
        if (hold > 0f)
            yield return new WaitForSecondsRealtime(hold);

        yield return FadeLaughVolume(0f, fadeOut);
        laughSource.Stop();
        laughRoutine = null;
    }

    private IEnumerator FadeLaughVolume(float target, float seconds)
    {
        float start = laughSource.volume;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, seconds);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            laughSource.volume = Mathf.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        laughSource.volume = target;
    }

    private void StartAmbience(AudioClip clip, float targetVolume, float fadeSeconds)
    {
        if (!clip || !ambienceSource)
            return;
        if (ambienceRoutine != null)
            StopCoroutine(ambienceRoutine);
        if (ambienceSource.clip != clip)
        {
            ambienceSource.Stop();
            ambienceSource.clip = clip;
            ambienceSource.volume = 0f;
            ambienceSource.loop = true;
        }
        if (!ambienceSource.isPlaying)
            ambienceSource.Play();
        ambienceRoutine = StartCoroutine(FadeAmbience(targetVolume, fadeSeconds, false));
    }

    private void FadeAmbienceOut(float fadeSeconds)
    {
        if (!ambienceSource || !ambienceSource.isPlaying)
            return;
        if (ambienceRoutine != null)
            StopCoroutine(ambienceRoutine);
        ambienceRoutine = StartCoroutine(FadeAmbience(0f, fadeSeconds, true));
    }

    private IEnumerator FadeAmbience(float targetVolume, float fadeSeconds, bool stopWhenDone)
    {
        float startVolume = ambienceSource.volume;
        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, fadeSeconds);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            ambienceSource.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            yield return null;
        }
        ambienceSource.volume = targetVolume;
        if (stopWhenDone)
        {
            ambienceSource.Stop();
            ambienceSource.clip = null;
        }
        ambienceRoutine = null;
    }

    private IEnumerator PlayFinalStingAndReturnAmbienceRoutine()
    {
        FadeAmbienceOut(0.15f);
        PlaySfx(finalHorrorStingClip);
        if (finalHorrorStingClip)
            yield return new WaitForSeconds(finalHorrorStingClip.length);
        StartAmbience(lowDroneAmbienceClip, ambienceVolume, ambienceFadeSeconds);
        finalStingRoutine = null;
    }
}
