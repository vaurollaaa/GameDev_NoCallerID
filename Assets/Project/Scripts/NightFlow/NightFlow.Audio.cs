using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    AudioSource jumpscareSource;
    Coroutine jumpscareRoutine;

    public void StartGameplayMusic()
    {
        if (!gameplayMusic || !gameplayMusicClip) return;
        gameplayMusic.clip = gameplayMusicClip;
        gameplayMusic.volume = gameplayMusicVolume;
        if (!gameplayMusic.isPlaying) gameplayMusic.Play();
    }

    public void PlaySfx(AudioClip clip) => Play(clip);

    public void PlayJumpscareSfx()
    {
        if (!jumpscareClip) return;

        if (!jumpscareSource)
        {
            jumpscareSource = gameObject.AddComponent<AudioSource>();
            jumpscareSource.playOnAwake = false;
            jumpscareSource.spatialBlend = 0f;
        }

        if (jumpscareRoutine != null)
            StopCoroutine(jumpscareRoutine);
        jumpscareRoutine = StartCoroutine(PlayJumpscareSfxRoutine());
    }

    IEnumerator PlayJumpscareSfxRoutine()
    {
        jumpscareSource.Stop();
        jumpscareSource.PlayOneShot(jumpscareClip, sfxVolume * 1.5f);
        yield return new WaitForSecondsRealtime(Mathf.Min(3f, jumpscareClip.length));
        jumpscareSource.Stop();
        jumpscareRoutine = null;
    }

    public void PlayStaticCue() => Play(staticCue);

    public IEnumerator PlayNight3FallingSounds()
    {
        if (GameState.Night != 3) yield break;

        if (!sfx || !night3FallingObjectClip)
        {
            Debug.LogError("NightFlow requires a falling sound clip for the Night 3 CCTV sequence.", this);
            yield break;
        }

        float previousPitch = sfx.pitch;
        float previousVolume = sfx.volume;
        sfx.Stop();
        sfx.clip = night3FallingObjectClip;
        sfx.pitch = 1.25f;
        sfx.volume = sfxVolume;
        sfx.time = 0f;
        sfx.Play();
        yield return new WaitWhile(() => sfx && sfx.isPlaying);
        sfx.pitch = previousPitch;
        sfx.volume = previousVolume;
    }

    AudioClip CreateStaticCue()
    {
        const int sampleRate = 22050;
        const int sampleCount = sampleRate / 5;
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(8147);
        for (int i = 0; i < samples.Length; i++)
        {
            float envelope = Mathf.Min(i / 180f, (samples.Length - i) / 180f);
            samples[i] = ((float)random.NextDouble() * 2f - 1f) * 0.12f * Mathf.Clamp01(envelope);
        }

        AudioClip clip = AudioClip.Create("CCTVStaticCue", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void Play(AudioClip clip)
    {
        if (clip && sfx) sfx.PlayOneShot(clip, sfxVolume);
    }
}
