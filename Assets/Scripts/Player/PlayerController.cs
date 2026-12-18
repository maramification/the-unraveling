using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;   // Player/Move
    [SerializeField] private InputActionReference jumpAction;   // Player/Jump

    [Header("Run")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float groundAcceleration = 70f;
    [SerializeField] private float airAcceleration = 45f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 3.5f;
    [SerializeField] private float baseGravityScale = 3f;
    [SerializeField] private float fallGravityMultiplier = 1.8f;
    [SerializeField] private float lowJumpGravityMultiplier = 2f;
    [SerializeField] private float maxFallSpeed = 20f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Ground check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.7f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private float moveInput;
    private bool jumpHeld;
    private float coyoteTimer;
    private float jumpBufferTimer;

    // Read-only state for the Animator (step 4) and later systems.
    public bool IsGrounded { get; private set; }
    public Vector2 Velocity => rb.linearVelocity;
    public float MoveInput => moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = baseGravityScale;
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        jumpAction.action.Enable();
    }

    private void OnDisable()
    {
        moveAction.action.Disable();
        jumpAction.action.Disable();
    }

    // Every rendered frame: read input only.
    private void Update()
    {
        moveInput = moveAction.action.ReadValue<Vector2>().x;
        jumpHeld = jumpAction.action.IsPressed();

        if (jumpAction.action.WasPressedThisFrame())
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;
    }

    // Fixed physics rate: all Rigidbody changes happen here.
    private void FixedUpdate()
    {
        CheckGround();
        Run();
        TryJump();
        ApplyGravity();
    }

    private void CheckGround()
    {
        bool touching = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
        // Not grounded while still moving up, so you can't jump twice right after take-off.
        IsGrounded = touching && rb.linearVelocity.y <= 0.01f;

        if (IsGrounded) coyoteTimer = coyoteTime;
        else coyoteTimer -= Time.fixedDeltaTime;
    }

    private void Run()
    {
        float targetSpeed = moveInput * moveSpeed;
        float accel = IsGrounded ? groundAcceleration : airAcceleration;
        Vector2 v = rb.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, targetSpeed, accel * Time.fixedDeltaTime);
        rb.linearVelocity = v;
    }

    private void TryJump()
    {
        if (jumpBufferTimer <= 0f || coyoteTimer <= 0f) return;

        // h = v² / 2g  →  v = √(2·g·h)
        float g = Mathf.Abs(Physics2D.gravity.y) * baseGravityScale;
        float jumpVelocity = Mathf.Sqrt(2f * g * jumpHeight);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
    }

    private void ApplyGravity()
    {
        float vy = rb.linearVelocity.y;

        if (vy < 0f)
            rb.gravityScale = baseGravityScale * fallGravityMultiplier;      // heavier fall
        else if (vy > 0f && !jumpHeld)
            rb.gravityScale = baseGravityScale * lowJumpGravityMultiplier;   // short hop on early release
        else
            rb.gravityScale = baseGravityScale;

        if (vy < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}