using System.Collections;
using UnityEngine;

public class PhoneRinger : MonoBehaviour
{
    [Header("Referensi")]
    public Transform phone;
    public AudioSource ringAudio;

    [Header("Getaran")]
    public float shakeAngle = 2.5f;
    public float shakeSpeed = 70f;
    [Tooltip("Geser posisi sedikit (meter). 0 = hanya berputar")]
    public float shakeMove = 0.004f;

    [Header("Ritme dering")]
    public float startDelay = 1f;
    public float shakeDuration = 0.8f;
    [Tooltip("Isi 0 kalau mau bergetar terus tanpa jeda")]
    public float pauseDuration = 1.2f;

    Vector3 startPos;
    Quaternion startRot;

    void Start()
    {
        if (phone == null) phone = transform;
        startPos = phone.localPosition;
        startRot = phone.localRotation;

        bool inMenu = FindFirstObjectByType<MainMenu>() != null;

        if (inMenu)
        {
            SilenceAudio();
        }
        else if (ringAudio != null)
        {
            ringAudio.loop = true;
            ringAudio.PlayDelayed(startDelay);
        }

        StartCoroutine(RingLoop());
    }

    void SilenceAudio()
    {
        foreach (AudioSource source in GetComponentsInChildren<AudioSource>(true))
            Kill(source);

        if (phone != null)
        {
            foreach (AudioSource source in phone.GetComponentsInChildren<AudioSource>(true))
                Kill(source);
        }

        if (ringAudio != null) Kill(ringAudio);
    }

    void Kill(AudioSource source)
    {
        source.playOnAwake = false;
        source.mute = true;
        source.Stop();
    }

    IEnumerator RingLoop()
    {
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            float t = 0f;
            while (t < shakeDuration)
            {
                t += Time.deltaTime;
                float s = Mathf.Sin(Time.time * shakeSpeed);
                phone.localRotation = startRot * Quaternion.Euler(0f, 0f, s * shakeAngle);
                phone.localPosition = startPos + new Vector3(s * shakeMove, 0f, 0f);
                yield return null;
            }

            phone.localRotation = startRot;
            phone.localPosition = startPos;

            if (pauseDuration > 0f)
                yield return new WaitForSeconds(pauseDuration);
        }
    }
}