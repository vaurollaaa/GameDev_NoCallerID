using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Header("Jeda antar rangkaian kedip (detik)")]
    public Vector2 idleRange = new Vector2(1.5f, 4f);

    [Header("Satu rangkaian kedip")]
    public Vector2Int flickersPerBurst = new Vector2Int(2, 4);
    public Vector2 dipDuration = new Vector2(0.1f, 0.2f);
    public Vector2 recoverDuration = new Vector2(0.25f, 0.5f);
    [Range(0f, 1f)] public float dipLevel = 0.1f;

    [Header("Mati total sesekali (dramatis)")]
    [Range(0f, 1f)] public float blackoutChance = 0f;
    public Vector2 blackoutDuration = new Vector2(0.6f, 1.2f);

    [Header("Dengung halus saat nyala")]
    [Range(0f, 0.3f)] public float hum = 0.04f;
    public float humSpeed = 6f;

    Light l;
    float baseIntensity;
    float level = 1f;
    float seed;

        public float BaseIntensity
    {
        get => baseIntensity;
        set => baseIntensity = value;
    }

    void Awake()
    {
        l = GetComponent<Light>();
        baseIntensity = l.intensity;
        seed = Random.value * 100f;
        l.enabled = true;
    }

    void OnEnable()
    {
        StartCoroutine(Loop());
    }

    void Update()
    {
        float n = (Mathf.PerlinNoise(Time.time * humSpeed, seed) - 0.5f) * 2f;
        l.intensity = baseIntensity * level * (1f + n * hum);
    }

    IEnumerator Loop()
    {
        while (true)
        {
            level = 1f;
            yield return new WaitForSeconds(Random.Range(idleRange.x, idleRange.y));

            int count = Random.Range(flickersPerBurst.x, flickersPerBurst.y + 1);
            for (int i = 0; i < count; i++)
            {
                level = dipLevel;
                yield return new WaitForSeconds(Random.Range(dipDuration.x, dipDuration.y));
                level = 1f;
                yield return new WaitForSeconds(Random.Range(recoverDuration.x, recoverDuration.y));
            }

            if (Random.value < blackoutChance)
            {
                level = 0f;
                yield return new WaitForSeconds(Random.Range(blackoutDuration.x, blackoutDuration.y));
            }
        }
    }
}