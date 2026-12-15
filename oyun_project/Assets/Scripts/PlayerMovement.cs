using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    private float horizontal;
    private float speed = 8f;
    private float jumpingPower = 16f;
    private bool isFacingRight = true;
    private float jumpCooldownTimer;
    private float coyoteTimer;
    private float jumpBufferTimer;

    private const float CoyoteDuration = 0.08f;
    private const float JumpBufferDuration = 0.1f;

    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private BoxCollider2D boxCollider;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Animator animator;

    [Header("Audio")]
    [SerializeField] private AudioClip jumpSound;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.7f;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (groundCheck == null) groundCheck = transform.Find("Ground Check");

        if (jumpSound == null)
        {
            jumpSound = Resources.Load<AudioClip>("Audio/jump");
#if UNITY_EDITOR
            if (jumpSound == null)
                jumpSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/XPrime_Assets/Audio/SFX/jump.wav");
#endif
        }
    }

    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!SaveSystem.TryGetCheckpoint(sceneName, out _) && SaveSystem.ConsumeRespawnShield())
            PlayerShield.ActivateTemporary(transform, SaveSystem.DefaultRespawnShieldDuration);
    }

    void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.deltaTime;
        }

        horizontal = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;

        bool grounded = IsGrounded();
        if (grounded)
        {
            coyoteTimer = CoyoteDuration;
        }
        else if (coyoteTimer > 0f)
        {
            coyoteTimer -= Time.deltaTime;
        }

        bool jumpPressed = keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
        bool jumpReleased = keyboard.spaceKey.wasReleasedThisFrame || keyboard.wKey.wasReleasedThisFrame || keyboard.upArrowKey.wasReleasedThisFrame;

        if (jumpPressed)
        {
            jumpBufferTimer = JumpBufferDuration;
        }
        else if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        if (jumpBufferTimer > 0f && coyoteTimer > 0f && jumpCooldownTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpingPower);
            SettingsUI.PlaySFX(jumpSound, jumpVolume);
            jumpCooldownTimer = 0.15f;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
        }

        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", Mathf.Abs(horizontal));
            animator.SetBool("IsJumping", !grounded);
        }

        Flip();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        rb.linearVelocity = new Vector2(horizontal * speed, rb.linearVelocity.y);
    }

    private bool IsGrounded()
    {
        // Scale-independent box check directly under the full width of the player's feet.
        if (boxCollider != null)
        {
            Bounds b = boxCollider.bounds;
            Vector2 checkCenter = new Vector2(b.center.x, b.min.y - 0.04f);
            Vector2 checkSize = new Vector2(Mathf.Max(0.1f, b.size.x * 0.85f), 0.16f);
            Collider2D[] boxHits = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f);
            for (int i = 0; i < boxHits.Length; i++)
            {
                if (IsValidGroundHit(boxHits[i]))
                {
                    return true;
                }
            }
        }

        if (groundCheck != null)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(groundCheck.position, 0.15f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsValidGroundHit(hits[i]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsValidGroundHit(Collider2D col)
    {
        if (col == null || col == boxCollider || col.isTrigger) return false;
        if (col.transform.IsChildOf(transform)) return false;
        return true;
    }

    /// <summary>Forces facing direction without desyncing movement flip logic (used by GadgetManager aiming).</summary>
    public void SetFacing(bool faceRight)
    {
        if (isFacingRight == faceRight) return;
        isFacingRight = faceRight;
        Vector3 localScale = transform.localScale;
        localScale.x = Mathf.Abs(localScale.x) * (faceRight ? 1f : -1f);
        transform.localScale = localScale;
    }

    private void Flip()
    {
        if (isFacingRight && horizontal < 0f || !isFacingRight && horizontal > 0f)
        {
            isFacingRight = !isFacingRight;
            Vector3 localScale = transform.localScale;
            localScale.x *= -1f;
            transform.localScale = localScale;
        }
    }
}