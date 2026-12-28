using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the player with WASD, dashes with Space and turns it (local +X) towards the mouse.
/// On death the player goes back to where it started, with full health.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;

    [Header("Dash")]
    [SerializeField, Min(0f)] private float dashSpeed = 20f;
    [SerializeField, Min(0f)] private float dashDuration = 0.15f;
    [Tooltip("Seconds from the start of a dash until the next one.")]
    [SerializeField, Min(0f)] private float dashCooldown = 0.8f;

    private Rigidbody2D body;
    private Camera cam;
    private Vector2 moveInput;
    private Vector2 mouseWorldPosition;
    private Vector2 dashDirection;
    private float dashTimeLeft;
    private float nextDashTime;
    private Vector2 startPosition;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        startPosition = transform.position;
        if (TryGetComponent(out HealthComponent health)) health.Died += Respawn;
    }

    private void Respawn(HealthComponent health)
    {
        health.RestoreFullHealth();
        dashTimeLeft = 0f;
        body.linearVelocity = Vector2.zero;
        body.position = startPosition;
        transform.position = startPosition;
    }

    private void Update()
    {
        moveInput = ReadMoveInput();

        if (cam != null && Mouse.current != null)
            mouseWorldPosition = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) TryDash();
    }

    private void FixedUpdate()
    {
        if (dashTimeLeft > 0f)
        {
            dashTimeLeft -= Time.fixedDeltaTime;
            body.linearVelocity = dashDirection * dashSpeed;
        }
        else
        {
            body.linearVelocity = moveInput * moveSpeed;
        }

        Vector2 toMouse = mouseWorldPosition - body.position;
        if (toMouse.sqrMagnitude > 0.001f)
            body.SetRotation(Mathf.Atan2(toMouse.y, toMouse.x) * Mathf.Rad2Deg);
    }

    // Dashes where the player is moving, or where it is facing when standing still.
    private void TryDash()
    {
        if (Time.time < nextDashTime) return;

        nextDashTime = Time.time + dashCooldown;
        dashTimeLeft = dashDuration;
        dashDirection = moveInput != Vector2.zero ? moveInput : (Vector2)transform.right;
    }

    private static Vector2 ReadMoveInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed) input.y += 1;
        if (keyboard.sKey.isPressed) input.y -= 1;
        if (keyboard.dKey.isPressed) input.x += 1;
        if (keyboard.aKey.isPressed) input.x -= 1;
        return input.normalized; // diagonals are not faster
    }
}
