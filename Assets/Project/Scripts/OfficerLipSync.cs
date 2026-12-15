using UnityEngine;

/// <summary>Simple text-driven lip movement for the officer's ARKit-style viseme blend shapes.</summary>
[DisallowMultipleComponent]
public sealed class OfficerLipSync : MonoBehaviour
{
    [SerializeField]
    private SkinnedMeshRenderer face;

    [SerializeField]
    private AudioSource voice;

    [SerializeField]
    private string[] visemes = { "aa", "oh", "ou", "E", "ih" };

    [SerializeField, Range(0f, 100f)]
    private float maxWeight = 48f;

    [SerializeField, Min(0.01f)]
    private float smoothing = 15f;

    [SerializeField, Min(0.02f)]
    private float switchInterval = 0.11f;

    private int[] indices;
    private float[] current;
    private int activeViseme;
    private float switchTimer;
    private float speakingUntil;

    private void Awake()
    {
        if (!face)
        {
            SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer renderer in renderers)
                if (renderer.name == "AvatarHead")
                {
                    face = renderer;
                    break;
                }
            if (!face && renderers.Length > 0)
                face = renderers[0];
        }
        if (voice && !voice.playOnAwake)
            voice.Stop();
        if (!face || !face.sharedMesh || visemes == null)
            return;

        indices = new int[visemes.Length];
        current = new float[visemes.Length];
        for (int i = 0; i < visemes.Length; i++)
        {
            indices[i] = face.sharedMesh.GetBlendShapeIndex(visemes[i]);
            if (indices[i] >= 0)
                current[i] = face.GetBlendShapeWeight(indices[i]);
        }
    }

    private void Update()
    {
        if (!face || indices == null)
            return;
        bool speaking = Time.time < speakingUntil || (voice && voice.isPlaying);
        switchTimer -= Time.deltaTime;
        if (speaking && switchTimer <= 0f)
        {
            switchTimer = switchInterval;
            if (indices.Length > 1)
            {
                int next = Random.Range(0, indices.Length);
                if (next == activeViseme)
                    next = (next + 1) % indices.Length;
                activeViseme = next;
            }
        }

        float pulse = speaking ? 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 17f)) : 0f;
        for (int i = 0; i < indices.Length; i++)
        {
            if (indices[i] < 0)
                continue;
            float target = speaking && i == activeViseme ? maxWeight * pulse : 0f;
            current[i] = Mathf.Lerp(current[i], target, smoothing * Time.deltaTime);
            face.SetBlendShapeWeight(indices[i], current[i]);
        }
    }

    public void Speak(float duration)
    {
        speakingUntil = Time.time + Mathf.Max(0.05f, duration);

        Debug.Log("OfficerLipSync.Speak " + duration);
    }

    public void SpeakText(string text, float charDelay = 0.03f)
    {
        Speak((text == null ? 0 : text.Length) * Mathf.Max(0f, charDelay));
    }

    public void PlayVoice(AudioClip clip)
    {
        if (!voice || !clip)
            return;
        speakingUntil = 0f;
        voice.clip = clip;
        voice.Play();
    }

    public void Stop()
    {
        speakingUntil = 0f;
        if (voice && voice.isPlaying)
            voice.Stop();
    }
}
