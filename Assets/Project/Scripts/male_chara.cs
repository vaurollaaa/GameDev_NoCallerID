using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class male_chara : MonoBehaviour
{
    [Header("Referensi")]
    public Transform cameraTransform;

    [Tooltip("Opsional: isi dengan mesh kepala/rambut supaya tidak kelihatan oleh kamera (bayangan tetap ada)")]
    public Renderer[] hideFromCamera;

    [Header("Gerak")]
    public float moveSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Mouse Look")]
    public float mouseSensitivity = 0.05f;
    public float maxLookPerFrame = 3f;   // batas derajat per frame
    public float minPitch = -60f;        // batas lihat ke atas (minus = atas)
    public float maxPitch = 50f;         // batas lihat ke bawah

    CharacterController cc;
    float pitch;
    float velY;

    void Start()
    {
        cc = GetComponent<CharacterController>();

        if (cameraTransform == null)
            cameraTransform = GetComponentInChildren<Camera>().transform;

        LockCursor(true);

        // Sembunyikan hanya bagian yang kamu isi (misal kepala/rambut), badan tetap terlihat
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

        // Esc = lepas kursor, klik kiri = kunci lagi
        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);

        // ---- Mouse look ----
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 md = mouse.delta.ReadValue() * mouseSensitivity;
            md = Vector2.ClampMagnitude(md, maxLookPerFrame);

            transform.Rotate(0f, md.x, 0f);                 // putar badan (kiri-kanan)

            pitch -= md.y;                                  // putar kamera (atas-bawah)
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        // ---- Gerak WASD ----
        float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        float z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);

        Vector3 move = transform.right * x + transform.forward * z;
        move = Vector3.ClampMagnitude(move, 1f);
        float speed = kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;

        // ---- Gravitasi & lompat ----
        if (cc.isGrounded && velY < 0f) velY = -2f;         // menempel ke tanah/tanjakan

        if (cc.isGrounded && kb.spaceKey.wasPressedThisFrame)
            velY = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velY += gravity * Time.deltaTime;

        Vector3 velocity = move * speed;
        velocity.y = velY;
        cc.Move(velocity * Time.deltaTime);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}