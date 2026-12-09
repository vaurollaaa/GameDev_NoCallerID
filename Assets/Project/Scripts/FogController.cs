using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class FogController : MonoBehaviour
{
    [SerializeField] private float maxRate = 8f;
    [SerializeField] private float fadeInDuration = 4f;
    [SerializeField] private float fadeOutDuration = 3f;

    private ParticleSystem ps;
    private Coroutine routine;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        SetRate(0f);
    }

    public void StartFog()
    {
        if (routine != null) StopCoroutine(routine);
        if (!ps.isPlaying) ps.Play();
        routine = StartCoroutine(FadeRate(maxRate, fadeInDuration));
    }

    public void StopFog()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FadeOutAndStop());
    }

    private IEnumerator FadeRate(float target, float duration)
    {
        var em = ps.emission;
        float start = em.rateOverTime.constant;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetRate(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        SetRate(target);
    }

    private IEnumerator FadeOutAndStop()
    {
        yield return FadeRate(0f, fadeOutDuration);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void SetRate(float value)
    {
        var em = ps.emission;
        em.rateOverTime = value;
    }
}