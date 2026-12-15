using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class AudioVolumeSettings : MonoBehaviour
{
    const string MusicKey = "nocallerid.musicVolume";
    const string SfxKey = "nocallerid.sfxVolume";
    const string LegacyVolumeKey = "nocallerid.volume";
    const float DefaultVolume = 0.8f;
    const float ScanInterval = 0.2f;

    enum Channel { Music, Sfx }

    sealed class TrackedSource
    {
        public AudioSource source;
        public Channel channel;
        public float baseVolume;
        public float appliedVolume;
    }

    static AudioVolumeSettings instance;
    static bool initialized;
    static float musicVolume;
    static float sfxVolume;
    static bool savePending;
    static float saveAt;
    readonly Dictionary<AudioSource, TrackedSource> sources = new Dictionary<AudioSource, TrackedSource>();
    float nextScan;

    public static float MusicVolume
    {
        get { EnsureInstance(); return musicVolume; }
    }

    public static float SfxVolume
    {
        get { EnsureInstance(); return sfxVolume; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap() => EnsureInstance();

    static void EnsureInstance()
    {
        if (!initialized)
        {
            float legacyVolume = PlayerPrefs.GetFloat(LegacyVolumeKey, DefaultVolume);
            musicVolume = PlayerPrefs.GetFloat(MusicKey, legacyVolume);
            sfxVolume = PlayerPrefs.GetFloat(SfxKey, legacyVolume);
            initialized = true;
        }

        if (instance) return;
        GameObject host = new GameObject("AudioVolumeSettings");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<AudioVolumeSettings>();
    }

    void Awake()
    {
        if (instance && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        AudioListener.volume = 1f;
        nextScan = 0f;
    }

    public static void SetMusicVolume(float value) => SetVolume(Channel.Music, value);

    public static void SetSfxVolume(float value) => SetVolume(Channel.Sfx, value);

    static void SetVolume(Channel channel, float value)
    {
        EnsureInstance();
        value = Mathf.Clamp01(value);
        if (channel == Channel.Music)
        {
            if (Mathf.Approximately(musicVolume, value)) return;
            musicVolume = value;
            PlayerPrefs.SetFloat(MusicKey, value);
        }
        else
        {
            if (Mathf.Approximately(sfxVolume, value)) return;
            sfxVolume = value;
            PlayerPrefs.SetFloat(SfxKey, value);
        }

        savePending = true;
        saveAt = Time.unscaledTime + 0.5f;
        instance.ApplyChannel(channel);
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + ScanInterval;
            DiscoverSources();
        }

        if (savePending && Time.unscaledTime >= saveAt)
        {
            savePending = false;
            PlayerPrefs.Save();
        }

        List<AudioSource> removed = null;
        foreach (KeyValuePair<AudioSource, TrackedSource> entry in sources)
        {
            TrackedSource tracked = entry.Value;
            if (!tracked.source)
            {
                if (removed == null) removed = new List<AudioSource>();
                removed.Add(entry.Key);
                continue;
            }

            if (!Mathf.Approximately(tracked.source.volume, tracked.appliedVolume))
            {
                tracked.baseVolume = tracked.source.volume;
                Apply(tracked);
            }
        }

        if (removed != null)
            foreach (AudioSource source in removed) sources.Remove(source);
    }

    void DiscoverSources()
    {
        foreach (AudioSource source in Resources.FindObjectsOfTypeAll<AudioSource>())
        {
            if (!source || !source.gameObject.scene.IsValid() || !source.gameObject.scene.isLoaded ||
                sources.ContainsKey(source))
                continue;

            Channel channel = IsMusic(source) ? Channel.Music : Channel.Sfx;
            var tracked = new TrackedSource
            {
                source = source,
                channel = channel,
                baseVolume = source.volume
            };
            sources.Add(source, tracked);
            Apply(tracked);
        }
    }

    static bool IsMusic(AudioSource source)
    {
        if (!source.loop) return false;
        ShieldEnvironment environment = source.GetComponentInParent<ShieldEnvironment>();
        if (environment) return environment.IsMusicSource(source);
        if (PhoneCallManager.IsCallAudio(source)) return false;
        if (source.GetComponentInParent<PhoneRinger>() ||
            source.GetComponentInParent<PhoneCallManager>() ||
            source.GetComponentInParent<CCTVSystem>())
            return false;
        return true;
    }

    void ApplyChannel(Channel channel)
    {
        foreach (TrackedSource tracked in sources.Values)
            if (tracked.channel == channel) Apply(tracked);
    }

    static void Apply(TrackedSource tracked)
    {
        if (!tracked.source) return;
        float setting = tracked.channel == Channel.Music ? musicVolume : sfxVolume;
        tracked.appliedVolume = tracked.baseVolume * setting;
        tracked.source.volume = tracked.appliedVolume;
    }

    void OnApplicationQuit() => PlayerPrefs.Save();

    void OnApplicationPause(bool paused)
    {
        if (paused) PlayerPrefs.Save();
    }
}
