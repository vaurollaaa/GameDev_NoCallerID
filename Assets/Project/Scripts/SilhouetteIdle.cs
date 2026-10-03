using UnityEngine;

public class SilhouetteIdle : MonoBehaviour
{
    [Header("Goyang badan")]
    public float swayAngle = 2.5f;      // derajat kiri-kanan
    public float swaySpeed = 0.6f;
    public float breathAmount = 0.01f;  // naik-turun napas (meter)

    [Header("Kepala")]
    public float headTilt = 12f;        // derajat miring kepala
    public float headSpeed = 0.35f;

    [Header("Gerak kaget (twitch)")]
    public float twitchMinDelay = 3f;
    public float twitchMaxDelay = 7f;
    public float twitchAngle = 10f;

    Vector3 startPos;
    Quaternion startRot;
    Animator anim;
    Transform head;
    float nextTwitch;
    float twitchT = 1f;
    float twitchDir = 1f;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;

        anim = GetComponentInChildren<Animator>();
        if (anim != null && anim.isHuman)
            head = anim.GetBoneTransform(HumanBodyBones.Head);

        nextTwitch = Time.time + Random.Range(twitchMinDelay, twitchMaxDelay);
    }

    void Update()
    {
        float t = Time.time;

        // goyang pelan seperti tidak seimbang
        float sway = Mathf.Sin(t * swaySpeed) * swayAngle
                   + Mathf.Sin(t * swaySpeed * 2.3f) * swayAngle * 0.3f;
        transform.localRotation = startRot * Quaternion.Euler(0f, 0f, sway);

        // napas
        transform.localPosition = startPos +
            new Vector3(0f, Mathf.Sin(t * 1.2f) * breathAmount, 0f);

        // twitch mendadak, lalu kembali pelan
        if (Time.time >= nextTwitch)
        {
            twitchT = 0f;
            twitchDir = Random.value > 0.5f ? 1f : -1f;
            nextTwitch = Time.time + Random.Range(twitchMinDelay, twitchMaxDelay);
        }
        if (twitchT < 1f) twitchT += Time.deltaTime * 2.5f;
    }

    void LateUpdate()
    {
        if (head == null) return;

        float tilt = Mathf.Sin(Time.time * headSpeed) * headTilt;
        float twitch = (1f - Mathf.Clamp01(twitchT)) * twitchAngle * twitchDir;
        head.localRotation *= Quaternion.Euler(0f, twitch, tilt);
    }
}