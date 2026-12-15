using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AI controller for half-destroyed one-legged robots.
/// Remains stationary at its post until it spots the player within line-of-sight,
/// then limps slowly after them (easy to escape). Integrates with EnemyStunHandler
/// (IStunnable) and NoiseInvestigator (IHearNoise).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class DestroyedRobotAI : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Slow chase speed (one-legged limp, easy for Dr. Watt to outrun).")]
    [SerializeField, Min(0.1f)] private float chaseSpeed = 2.0f;
    [Tooltip("If enabled, slowly limps back to its starting spot after losing sight of the player.")]
    [SerializeField] private bool returnToStartPosition = true;
    [SerializeField, Min(0.1f)] private float returnSpeed = 1.2f;
    [SerializeField] private bool startFacingRight = true;
    [Tooltip("Stop before walking off a ledge while chasing.")]
    [SerializeField] private bool avoidLedges = true;

    [Header("Vision")]
    [Tooltip("Distance at which the destroyed robot notices the player (requires line of sight).")]
    [SerializeField, Min(0.5f)] private float sightRange = 6.5f;
    [Tooltip("Distance beyond which the robot gives up chasing.")]
    [SerializeField, Min(0.5f)] private float loseSightRange = 9.0f;
    [SerializeField, Min(0.2f)] private float verticalSightTolerance = 2.5f;
    [Tooltip("If checked, only spots the player in the direction it is facing.")]
    [SerializeField] private bool requireFacingPlayer = false;
    [SerializeField, Min(0.1f)] private float loseSightDelay = 1.5f;
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.35f);

    [Header("Combat & Feedback")]
    [SerializeField] private bool killPlayerOnContact = true;
    [SerializeField] private GameObject alertIcon;
    [SerializeField] private AudioClip alertSound;

    private static readonly int SpeedParam = Animator.StringToHash("Speed");

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private Animator animator;
    private IStunnable stunnable;
    private NoiseInvestigator noiseInvestigator;
    private Transform playerTransform;

    private Vector2 startPosition;
    private bool isFacingRight;
    private bool isChasing;
    private float lostSightTimer;
    private bool hasKilled;

    public bool IsChasing => isChasing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        stunnable = GetComponent<IStunnable>();
        noiseInvestigator = GetComponent<NoiseInvestigator>();

        startPosition = transform.position;
        isFacingRight = transform.localScale.x >= 0f ? startFacingRight : !startFacingRight;
        ApplyFacing(startFacingRight);

        if (alertIcon != null)
            alertIcon.SetActive(false);
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        if (playerTransform == null)
            FindPlayer();

        if (IsStunned())
        {
            if (isChasing) StopChasing();
            UpdateAnimator(0f);
            return;
        }

        if (IsInvestigatingNoise())
        {
            if (isChasing) StopChasing();
            UpdateAnimator(Mathf.Abs(rb.linearVelocity.x));
            return;
        }

        bool canSee = CanSeePlayer();
        if (canSee)
        {
            if (!isChasing) StartChasing();
            lostSightTimer = 0f;
        }
        else if (isChasing)
        {
            lostSightTimer += Time.deltaTime;
            float dist = playerTransform != null
                ? Vector2.Distance(transform.position, playerTransform.position)
                : float.MaxValue;

            if (lostSightTimer >= loseSightDelay || dist > loseSightRange)
            {
                StopChasing();
            }
        }

        UpdateAnimator(Mathf.Abs(rb.linearVelocity.x));
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (IsStunned())
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Yield movement while NoiseInvestigator walks toward a Decoy.
        if (IsInvestigatingNoise()) return;

        if (isChasing && playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.2f)
            {
                float dir = Mathf.Sign(dx);
                ApplyFacing(dir > 0f);

                if (avoidLedges && !HasGroundAhead(dir))
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
                else
                {
                    rb.linearVelocity = new Vector2(dir * chaseSpeed, rb.linearVelocity.y);
                }
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            return;
        }

        if (returnToStartPosition)
        {
            float dxHome = startPosition.x - transform.position.x;
            if (Mathf.Abs(dxHome) > 0.25f)
            {
                float dir = Mathf.Sign(dxHome);
                if (!avoidLedges || HasGroundAhead(dir))
                {
                    ApplyFacing(dir > 0f);
                    rb.linearVelocity = new Vector2(dir * returnSpeed, rb.linearVelocity.y);
                    return;
                }
            }
        }

        // Stand still in place when idle.
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void StartChasing()
    {
        isChasing = true;
        lostSightTimer = 0f;

        if (alertIcon != null)
            alertIcon.SetActive(true);

        if (alertSound != null)
            AudioSource.PlayClipAtPoint(alertSound, transform.position, 0.7f);
    }

    private void StopChasing()
    {
        isChasing = false;
        lostSightTimer = 0f;

        if (alertIcon != null && !IsInvestigatingNoise())
            alertIcon.SetActive(false);
    }

    private bool CanSeePlayer()
    {
        if (playerTransform == null) return false;

        Vector2 eyePos = (Vector2)transform.position + new Vector2(eyeOffset.x * (isFacingRight ? 1f : -1f), eyeOffset.y);
        Vector2 targetPos = (Vector2)playerTransform.position;
        Vector2 delta = targetPos - eyePos;

        float activeRange = isChasing ? loseSightRange : sightRange;
        if (delta.sqrMagnitude > activeRange * activeRange) return false;
        if (Mathf.Abs(delta.y) > verticalSightTolerance) return false;

        if (requireFacingPlayer && !isChasing)
        {
            float facingSign = isFacingRight ? 1f : -1f;
            if (delta.x * facingSign < 0f) return false;
        }

        return HasClearLineOfSight(eyePos, targetPos);
    }

    private bool HasClearLineOfSight(Vector2 from, Vector2 to)
    {
        RaycastHit2D[] hits = Physics2D.LinecastAll(from, to);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col == bodyCollider || col.transform.IsChildOf(transform)) continue;
            if (col.transform == playerTransform || col.transform.IsChildOf(playerTransform)) continue;
            return false;
        }
        return true;
    }

    private bool HasGroundAhead(float dir)
    {
        if (bodyCollider == null) return true;
        Bounds b = bodyCollider.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.15f), b.min.y + 0.1f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 0.8f);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger) continue;
            if (col == bodyCollider || col.transform.IsChildOf(transform)) continue;
            if (playerTransform != null && (col.transform == playerTransform || col.transform.IsChildOf(playerTransform))) continue;
            return true;
        }
        return false;
    }

    private void ApplyFacing(bool faceRight)
    {
        isFacingRight = faceRight;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (faceRight ? 1f : -1f);
        transform.localScale = s;
    }

    private void UpdateAnimator(float horizontalSpeed)
    {
        if (animator == null) return;
        animator.SetFloat(SpeedParam, horizontalSpeed);
    }

    private bool IsStunned() => stunnable != null && stunnable.IsStunned;
    private bool IsInvestigatingNoise() => noiseInvestigator != null && noiseInvestigator.IsInvestigating;

    private void FindPlayer()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) playerTransform = pm.transform;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryKillPlayer(collision.collider);
    private void OnCollisionStay2D(Collision2D collision) => TryKillPlayer(collision.collider);
    private void OnTriggerEnter2D(Collider2D other) => TryKillPlayer(other);

    private void TryKillPlayer(Collider2D other)
    {
        if (!killPlayerOnContact || hasKilled || IsStunned()) return;
        if (other == null) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;
        if (PlayerShield.TryAbsorbHit(other, transform.position)) return;

        hasKilled = true;
        SaveSystem.KillPlayerAndReloadScene();
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eye = transform.position + new Vector3(eyeOffset.x, eyeOffset.y, 0f);
        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.7f);
        Gizmos.DrawWireSphere(eye, sightRange);
        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.25f);
        Gizmos.DrawWireSphere(eye, loseSightRange);
    }
}
