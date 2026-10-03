using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class MaleChara : MonoBehaviour
{
    [Header("Referensi")]
    public Transform cameraTransform;
    public Renderer[] hideFromCamera;

    [Header("Gerak")]
    public float moveSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Mouse Look (Biasa)")]
    public float mouseSensitivity = 0.05f;
    public float maxLookPerFrame = 3f;
    public float minPitch = -60f;
    public float maxPitch = 50f;

    [Header("Mouse Look (Saat Duduk)")]
    [Tooltip("Batas tengok kiri-kanan saat duduk (misal 70 derajat ke kiri & kanan)")]
    public float maxYawSitting = 70f; 

    [HideInInspector] public bool isSitting = false;

    private CharacterController cc;
    private float pitch;
    private float yawSitting; 
    private float velY;

    void Start()
    {
        cc = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        LockCursor(true);

        foreach (var r in hideFromCamera)
        {
            if (r != null)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);

        // ---- MOUSE LOOK LOGIC ----
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 md = mouse.delta.ReadValue() * mouseSensitivity;
            md = Vector2.ClampMagnitude(md, maxLookPerFrame);

            if (!isSitting)
            {
                // SAAT BERDIRI: Putar seluruh badan karakter (kiri-kanan) & kamera (atas-bawah)
                transform.Rotate(0f, md.x, 0f);

                pitch -= md.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

                if (cameraTransform != null)
                {
                    cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
                }
            }
            else
            {
                // SAAT DUDUK: Tambahkan delta mouse ke posisi awal rotasi duduk
                pitch -= md.y;
                pitch = Mathf.Clamp(pitch, -30f, 40f); 

                yawSitting += md.x;
                yawSitting = Mathf.Clamp(yawSitting, -maxYawSitting, maxYawSitting); 

                if (cameraTransform != null)
                {
                    cameraTransform.localEulerAngles = new Vector3(pitch, yawSitting, 0f);
                }
            }
        }

        // Hentikan pergerakan WASD & Gravitasi jika sedang duduk
        if (isSitting || (cc != null && !cc.enabled)) return;

        // ---- Gerak WASD ----
        float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        float z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);

        Vector3 move = transform.right * x + transform.forward * z;
        move = Vector3.ClampMagnitude(move, 1f);
        float speed = kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;

        if (cc.isGrounded && velY < 0f) velY = -2f;

        if (cc.isGrounded && kb.spaceKey.wasPressedThisFrame)
            velY = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velY += gravity * Time.deltaTime;

        Vector3 velocity = move * speed;
        velocity.y = velY;
        cc.Move(velocity * Time.deltaTime);
    }

    /// <summary>
    /// Set posisi rotasi kamera awal saat duduk & sinkronkan variabel mouse look
    /// </summary>
    public void SetSittingCameraView(Vector3 initialRotation)
    {
        // Normalisasi sudut dari 0..360 menjadi -180..180 agar tidak error saat di-clamp
        pitch = NormalizeAngle(initialRotation.x);
        yawSitting = NormalizeAngle(initialRotation.y);

        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(pitch, yawSitting, initialRotation.z);
        }
    }

    /// <summary>
    /// Reset posisi berdiri normal
    /// </summary>
    public void ResetToStandingView()
    {
        pitch = 0f;
        yawSitting = 0f;
        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = Vector3.zero;
        }
    }

    /// <summary>
    /// Pembantu konversi sudut Unity (0 to 360) ke rentang (-180 to 180)
    /// </summary>
    private float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}