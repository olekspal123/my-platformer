using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Рух")]
    [SerializeField, Range(1f, 20f)] private float maxSpeed = 8f;
    [SerializeField, Range(5f, 200f)] private float acceleration = 70f;
    [SerializeField, Range(5f, 200f)] private float deceleration = 90f;

    [Header("Земля")]
    [SerializeField] private Transform groundCheck;
    [SerializeField, Range(0.05f, 0.5f)] private float groundCheckRadius = 0.16f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Стрибок")]
    [SerializeField, Range(0.5f, 8f)] private float jumpHeight = 3.5f;
    [SerializeField, Range(0.5f, 8f)] private float baseGravity = 3f;
    [SerializeField, Range(1f, 6f)] private float fallMultiplier = 2.2f;
    [SerializeField, Range(1f, 8f)] private float lowJumpMultiplier = 3.5f;

    [Header("Прийоми тюнінгу")]
    [SerializeField, Range(0f, 0.4f)] private float coyoteTime = 0.12f;
    [SerializeField, Range(0f, 0.4f)] private float jumpBufferTime = 0.15f;

    [Header("Вигляд")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Зворотний зв'язок")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField, Range(1f, 30f)] private float hardLandingSpeed = 16f;
    [SerializeField, Range(0.05f, 1f)] private float hardLandingImpulseForce = 0.3f;

    [Header("Взаємодія")]
    [SerializeField] private Transform interactPoint;
    [SerializeField, Range(0.2f, 1.5f)] private float interactRadius = 0.6f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Звук")]
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip[] footsteps;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariance = 0.12f;
    [SerializeField, Range(0.1f, 0.8f)] private float stepInterval = 0.32f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private const float InputDeadzone = 0.01f;
    private const float GroundRefillVelocityCap = 0.01f;
    private const float FootstepSpeedThreshold = 0.5f;

    private Rigidbody2D body;
    private PlayerControls controls;

    private float moveInput;
    private bool isGrounded;
    private float coyoteCounter;
    private float jumpBufferCounter;

    private bool wasGrounded;
    private float fallSpeed;
    private float stepTimer;

    private float JumpVelocity =>
        Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * baseGravity * jumpHeight);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        controls = new PlayerControls();

        if (impulseSource == null)
            impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    private void OnEnable() => controls.Player.Enable();
    private void OnDisable() => controls.Player.Disable();
    private void OnDestroy() => controls.Dispose();

    private void Update()
    {
        if (PauseController.IsPaused) return;

        isGrounded = CheckGround();

        // Поповнюємо coyote лише коли стоїмо, щоб уникнути подвійного стрибка на злеті
        bool canRefill = isGrounded && body.linearVelocity.y <= GroundRefillVelocityCap;
        coyoteCounter = canRefill ? coyoteTime : coyoteCounter - Time.deltaTime;

        jumpBufferCounter = controls.Player.Jump.WasPressedThisFrame()
            ? jumpBufferTime
            : jumpBufferCounter - Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            Jump();
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }

        moveInput = controls.Player.Move.ReadValue<Vector2>().x;

        if (controls.Player.Interact.WasPressedThisFrame())
            TryInteract();

        UpdateVisuals();
        CheckLanding();
        UpdateFootsteps();
    }

    private void FixedUpdate()
    {
        float target = moveInput * maxSpeed;
        float rate = Mathf.Abs(target) > InputDeadzone ? acceleration : deceleration;
        float x = Mathf.MoveTowards(body.linearVelocity.x, target, rate * Time.fixedDeltaTime);
        body.linearVelocity = new Vector2(x, body.linearVelocity.y);

        if (body.linearVelocity.y < 0f)
        {
            body.gravityScale = baseGravity * fallMultiplier;
        }
        else if (body.linearVelocity.y > 0f && !controls.Player.Jump.IsPressed())
        {
            body.gravityScale = baseGravity * lowJumpMultiplier;
        }
        else
        {
            body.gravityScale = baseGravity;
        }
    }

    private bool CheckGround()
    {
        if (groundCheck == null) return false;
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private void Jump()
    {
        // Фіксуємо базову гравітацію ДО імпульсу, щоб висота завжди дорівнювала jumpHeight
        body.gravityScale = baseGravity;
        body.linearVelocity = new Vector2(body.linearVelocity.x, JumpVelocity);
    }

    private void UpdateVisuals()
    {
        // Анімація керується фактичною швидкістю тіла, а не натиснутою клавішею
        if (animator != null)
            animator.SetFloat(SpeedHash, Mathf.Abs(body.linearVelocity.x));

        if (spriteRenderer != null && Mathf.Abs(moveInput) > InputDeadzone)
            spriteRenderer.flipX = moveInput < 0f;
    }

    private void CheckLanding()
    {
        if (!isGrounded)
            fallSpeed = Mathf.Max(fallSpeed, -body.linearVelocity.y);

        if (isGrounded && !wasGrounded)
            OnLanded(fallSpeed);

        if (isGrounded)
            fallSpeed = 0f;

        wasGrounded = isGrounded;
    }

    private void OnLanded(float speed)
    {
        if (speed < hardLandingSpeed) return;

        if (impulseSource != null)
            impulseSource.GenerateImpulseWithForce(hardLandingImpulseForce);
    }

    private void TryInteract()
    {
        if (interactPoint == null) return;

        Collider2D hit = Physics2D.OverlapCircle(
            interactPoint.position, interactRadius, interactableLayer);
        if (hit != null && hit.TryGetComponent(out IInteractable target))
            target.Interact();
    }

    private void UpdateFootsteps()
    {
        bool running = isGrounded && Mathf.Abs(body.linearVelocity.x) > FootstepSpeedThreshold;
        if (!running)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            PlayFootstep();
            stepTimer = stepInterval;
        }
    }

    private void PlayFootstep()
    {
        if (source == null || footsteps == null || footsteps.Length == 0) return;

        AudioClip clip = footsteps[Random.Range(0, footsteps.Length)];
        source.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        source.PlayOneShot(clip);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Application.isPlaying && isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }

        if (interactPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(interactPoint.position, interactRadius);
        }
    }
}
