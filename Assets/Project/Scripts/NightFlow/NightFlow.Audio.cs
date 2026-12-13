using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    public void StartGameplayMusic()
    {
        if (!gameplayMusic || !gameplayMusicClip) return;
        gameplayMusic.clip = gameplayMusicClip;
        gameplayMusic.volume = gameplayMusicVolume;
        if (!gameplayMusic.isPlaying) gameplayMusic.Play();
    }

    public void PlaySfx(AudioClip clip) => Play(clip);

    public void PlayStaticCue() => Play(staticCue);

    public IEnumerator PlayNight3FallingSounds()
    {
        if (GameState.Night != 3) yield break;

        if (!sfx || !night3FallingObjectClip || !night3FallingFollowupClip)
        {
            Debug.LogError("NightFlow requires both falling sound clips for the Night 3 CCTV sequence.", this);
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
        yield return new WaitForSecondsRealtime(Mathf.Min(2f, night3FallingObjectClip.length) / sfx.pitch);
        sfx.Stop();
        sfx.pitch = previousPitch;
        sfx.volume = previousVolume;

        Play(night3FallingFollowupClip);
        yield return new WaitWhile(() => sfx && sfx.isPlaying);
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
