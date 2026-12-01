using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Birinci şahıs: WASD yürüme, fare bakış, Space zıplama, Esc imleç.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("Hareket & Bakış")]
    [SerializeField] float moveSpeed = 4.5f;
    [SerializeField] float lookSensitivity = 0.12f;
    [SerializeField] float jumpHeight = 1.1f;
    [SerializeField] float gravity = -20f;
    [SerializeField] float minPitch = -85f;
    [SerializeField] float maxPitch = 85f;

    [Header("Kapsül & Kamera (Yerden Kamera Yüksekliği: ~1.3f)")]
    [SerializeField] float capsuleRadius = 0.18f;
    [SerializeField] float capsuleHeight = 1.0f;
    [SerializeField] float eyeHeight = 0.8f;
    [SerializeField] float stepOffset = 0.22f;
    [SerializeField] float cameraNearClip = 0.05f;
    [SerializeField] float cameraWallBuffer = 0.08f;

    CharacterController controller;
    Camera playerCamera;
    float yaw;
    float pitch;
    float verticalVelocity;
    float cameraOffsetFromFeet;

    void Awake()
    {
        transform.localScale = Vector3.one;

        controller = GetComponent<CharacterController>();
        if (controller == null)
            controller = gameObject.AddComponent<CharacterController>();

        ApplyCapsuleSettings();

        cameraOffsetFromFeet = eyeHeight + capsuleHeight * 0.5f;

        playerCamera = Camera.main;
        if (playerCamera != null)
        {
            playerCamera.nearClipPlane = cameraNearClip;
            playerCamera.transform.SetParent(transform, false);
            playerCamera.transform.localRotation = Quaternion.identity;
        }

        yaw = transform.eulerAngles.y;
        LockCursor(true);
    }

    void OnValidate()
    {
        capsuleHeight = Mathf.Max(0.5f, capsuleHeight);
        capsuleRadius = Mathf.Max(0.05f, capsuleRadius);
        eyeHeight = Mathf.Clamp(eyeHeight, 0.1f, capsuleHeight * 0.5f);
        cameraOffsetFromFeet = eyeHeight + capsuleHeight * 0.5f;
        cameraNearClip = Mathf.Max(0.01f, cameraNearClip);
        cameraWallBuffer = Mathf.Max(0.01f, cameraWallBuffer);

        if (controller != null)
            ApplyCapsuleSettings();

        if (playerCamera != null)
            playerCamera.nearClipPlane = cameraNearClip;
    }

    void ApplyCapsuleSettings()
    {
        controller.height = capsuleHeight;
        controller.radius = capsuleRadius;
        controller.center = Vector3.zero;
        controller.stepOffset = Mathf.Min(stepOffset, capsuleRadius);
        controller.skinWidth = 0.06f;
    }

    void Update()
    {
        HandleCursor();
        Look();
        Move();
    }

    void LateUpdate()
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (playerCamera == null)
            return;

        float feetY = transform.position.y - controller.height * 0.5f;
        Vector3 camPos = transform.position;
        camPos.y = feetY + cameraOffsetFromFeet;
        camPos -= transform.forward * 0.08f;
        camPos = PushCameraOutOfWalls(camPos);

        playerCamera.transform.position = camPos;
        playerCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    Vector3 PushCameraOutOfWalls(Vector3 cameraPosition)
    {
        float probeRadius = cameraNearClip + cameraWallBuffer;
        Vector3 lookDir = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;

        if (Physics.SphereCast(
                cameraPosition,
                cameraNearClip,
                lookDir,
                out RaycastHit lookHit,
                probeRadius,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)
            && !IsSelf(lookHit.collider))
        {
            cameraPosition -= lookDir * (probeRadius - lookHit.distance + 0.02f);
        }

        Vector3 fromBody = cameraPosition - transform.position;
        float bodyDistance = fromBody.magnitude;
        if (bodyDistance > 0.01f
            && Physics.SphereCast(
                transform.position,
                probeRadius,
                fromBody / bodyDistance,
                out RaycastHit bodyHit,
                bodyDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)
            && !IsSelf(bodyHit.collider))
        {
            cameraPosition = transform.position + fromBody / bodyDistance * Mathf.Max(0f, bodyHit.distance - 0.02f);
        }

        return cameraPosition;
    }

    bool IsSelf(Collider hit)
    {
        return hit != null && (hit.transform == transform || hit.transform.IsChildOf(transform));
    }

    void HandleCursor()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            LockCursor(false);
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && !IsPointerOverUi())
            LockCursor(true);
    }

    void Look()
    {
        if (Cursor.lockState != CursorLockMode.Locked || Mouse.current == null)
            return;

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * lookSensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, minPitch, maxPitch);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    void Move()
    {
        Vector2 input = ReadMoveInput();
        Vector3 moveDir = transform.right * input.x + transform.forward * input.y;
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        if (controller.isGrounded)
        {
            if (verticalVelocity < 0f)
                verticalVelocity = -2f;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDir * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    static Vector2 ReadMoveInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return Vector2.zero;

        float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
    }

    static void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    static bool IsPointerOverUi()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}