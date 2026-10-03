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

    [Header("Mouse Look (Responsif & Smooth)")]
    [Tooltip("Sensitivitas mouse (Rekomendasi: 10 - 30)")]
    public float mouseSensitivity = 15f;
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
            // Ambil delta mouse dan kalikan dengan sensitivitas & Time.deltaTime agar frame-rate independent
            Vector2 mouseDelta = mouse.delta.ReadValue() * (mouseSensitivity * 0.1f);

            if (!isSitting)
            {
                // SAAT BERDIRI: Putar badan karakter (Y-axis) & Kamera (X-axis)
                transform.Rotate(0f, mouseDelta.x, 0f);

                pitch -= mouseDelta.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

                if (cameraTransform != null)
                {
                    cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
                }
            }
            else
            {
                // SAAT DUDUK: Kamera bebas menengok dalam batas maxYawSitting
                pitch -= mouseDelta.y;
                pitch = Mathf.Clamp(pitch, -30f, 40f);

                yawSitting += mouseDelta.x;
                yawSitting = Mathf.Clamp(yawSitting, -maxYawSitting, maxYawSitting);

                if (cameraTransform != null)
                {
                    cameraTransform.localEulerAngles = new Vector3(pitch, yawSitting, 0f);
                }
            }
        }

        // Hentikan pergerakan WASD & Gravitasi jika sedang duduk
        if (isSitting || (cc != null && !cc.enabled)) return;

        // ---- GERAK WASD ----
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
        pitch = NormalizeAngle(initialRotation.x);
        yawSitting = NormalizeAngle(initialRotation.y);

        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(pitch, yawSitting, 0f);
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