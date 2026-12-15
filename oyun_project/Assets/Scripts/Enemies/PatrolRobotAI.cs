using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AI controller for complete patrol robots.
/// Walks back and forth between optional waypoints (or within a patrol range around its spawn),
/// automatically turns at walls/ledges, spots the player strictly within its forward vision cone
/// with clear line-of-sight, and chases faster than half-destroyed robots.
/// Integrates with EnemyStunHandler (IStunnable) and NoiseInvestigator (IHearNoise).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class PatrolRobotAI : MonoBehaviour
{
    [Header("Patrol")]
    [Tooltip("Optional left/first patrol marker. Leave empty to auto-patrol around starting position.")]
    [SerializeField] private Transform waypointA;
    [Tooltip("Optional right/second patrol marker. Leave empty to auto-patrol around starting position.")]
    [SerializeField] private Transform waypointB;
    [Tooltip("Half-width patrol distance used when waypoints are not assigned.")]
    [SerializeField, Min(0.5f)] private float patrolDistance = 4.0f;
    [SerializeField, Min(0.1f)] private float patrolSpeed = 2.6f;
    [Tooltip("Pause duration before turning around at each end of the patrol.")]
    [SerializeField, Min(0f)] private float turnPauseDuration = 0.35f;
    [SerializeField] private bool startFacingRight = true;
    [SerializeField] private bool checkWallsAndLedges = true;

    [Header("Chase & Vision (Sight Only)")]
    [Tooltip("Faster chase speed compared to half-destroyed robots.")]
    [SerializeField, Min(0.1f)] private float chaseSpeed = 5.2f;
    [Tooltip("Forward sight distance. The robot only spots the player inside this vision cone.")]
    [SerializeField, Min(0.5f)] private float visionRange = 8.0f;
    [Tooltip("Half-angle of the forward vision cone in degrees.")]
    [SerializeField, Range(5f, 80f)] private float visionHalfAngle = 35f;
    [Tooltip("How long after losing line-of-sight before returning to patrol.")]
    [SerializeField, Min(0.1f)] private float loseSightDelay = 1.8f;
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.35f);

    [Header("Combat & Feedback")]
    [SerializeField] private bool killPlayerOnContact = true;
    [SerializeField] private GameObject alertIcon;
    [SerializeField] private AudioClip alertSound;
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color chaseTint = new Color32(0xFF, 0xCC, 0xB8, 0xFF);

    private static readonly int SpeedParam = Animator.StringToHash("Speed");
    private static readonly int IsChasingParam = Animator.StringToHash("IsChasing");

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private IStunnable stunnable;
    private NoiseInvestigator noiseInvestigator;
    private Transform playerTransform;

    private float leftBoundX;
    private float rightBoundX;
    private bool isFacingRight;
    private bool isChasing;
    private float turnPauseTimer;
    private float lostSightTimer;
    private bool hasKilled;

    public bool IsChasing => isChasing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        stunnable = GetComponent<IStunnable>();
        noiseInvestigator = GetComponent<NoiseInvestigator>();

        ComputePatrolBounds();
        ApplyFacing(startFacingRight);

        if (alertIcon != null)
            alertIcon.SetActive(false);
    }

    private void Start()
    {
        FindPlayer();
    }

    /// <summary>Assigns patrol waypoints at runtime or from an Editor setup tool.</summary>
    public void SetWaypoints(Transform a, Transform b)
    {
        waypointA = a;
        waypointB = b;
        ComputePatrolBounds();
    }

    private void ComputePatrolBounds()
    {
        if (waypointA != null && waypointB != null)
        {
            leftBoundX = Mathf.Min(waypointA.position.x, waypointB.position.x);
            rightBoundX = Mathf.Max(waypointA.position.x, waypointB.position.x);
        }
        else
        {
            leftBoundX = transform.position.x - patrolDistance;
            rightBoundX = transform.position.x + patrolDistance;
        }
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        if (playerTransform == null)
            FindPlayer();

        if (IsStunned())
        {
            if (isChasing) StopChasing();
            UpdateAnimator(0f, false);
            return;
        }

        if (IsInvestigatingNoise())
        {
            if (isChasing) StopChasing();
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
                isFacingRight = rb.linearVelocity.x > 0f;
            UpdateAnimator(Mathf.Abs(rb.linearVelocity.x), false);
            return;
        }

        if (turnPauseTimer > 0f)
            turnPauseTimer -= Time.deltaTime;

        bool canSee = CanSeePlayerInVisionCone();
        if (canSee)
        {
            if (!isChasing) StartChasing();
            lostSightTimer = 0f;
        }
        else if (isChasing)
        {
            lostSightTimer += Time.deltaTime;
            if (lostSightTimer >= loseSightDelay)
                StopChasing();
        }

        UpdateAnimator(Mathf.Abs(rb.linearVelocity.x), isChasing);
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
            if (Mathf.Abs(dx) > 0.15f)
            {
                float dir = Mathf.Sign(dx);
                ApplyFacing(dir > 0f);

                if (checkWallsAndLedges && (!HasGroundAhead(dir) || HasWallAhead(dir)))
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

        // Patrol back and forth between leftBoundX and rightBoundX.
        if (turnPauseTimer > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float patrolDir = isFacingRight ? 1f : -1f;
        bool reachedBound = (isFacingRight && transform.position.x >= rightBoundX) ||
                            (!isFacingRight && transform.position.x <= leftBoundX);
        bool blockedAhead = checkWallsAndLedges && (HasWallAhead(patrolDir) || !HasGroundAhead(patrolDir));

        if (reachedBound || blockedAhead)
        {
            ApplyFacing(!isFacingRight);
            turnPauseTimer = turnPauseDuration;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(patrolDir * patrolSpeed, rb.linearVelocity.y);
    }

    private void StartChasing()
    {
        isChasing = true;
        lostSightTimer = 0f;
        turnPauseTimer = 0f;

        if (alertIcon != null)
            alertIcon.SetActive(true);

        if (spriteRenderer != null)
            spriteRenderer.color = chaseTint;

        if (alertSound != null)
            AudioSource.PlayClipAtPoint(alertSound, transform.position, 0.8f);
    }

    private void StopChasing()
    {
        isChasing = false;
        lostSightTimer = 0f;

        if (alertIcon != null && !IsInvestigatingNoise())
            alertIcon.SetActive(false);

        if (spriteRenderer != null)
            spriteRenderer.color = normalTint;
    }

    private bool CanSeePlayerInVisionCone()
    {
        if (playerTransform == null) return false;

        Vector2 facing = isFacingRight ? Vector2.right : Vector2.left;
        Vector2 eyePos = (Vector2)transform.position + new Vector2(eyeOffset.x * facing.x, eyeOffset.y);
        Vector2 targetPos = (Vector2)playerTransform.position;
        Vector2 toTarget = targetPos - eyePos;

        float sqrDist = toTarget.sqrMagnitude;
        if (sqrDist > visionRange * visionRange || sqrDist < 0.0001f) return false;

        float angle = Vector2.Angle(facing, toTarget);
        if (angle > visionHalfAngle) return false;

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

    private bool HasWallAhead(float dir)
    {
        if (bodyCollider == null) return false;
        Bounds b = bodyCollider.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.05f), b.center.y);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, new Vector2(dir, 0f), 0.25f);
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

    private bool HasGroundAhead(float dir)
    {
        if (bodyCollider == null) return true;
        Bounds b = bodyCollider.bounds;
        Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.18f), b.min.y + 0.1f);
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 0.85f);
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

    private void UpdateAnimator(float horizontalSpeed, bool chasing)
    {
        if (animator == null) return;
        animator.SetFloat(SpeedParam, horizontalSpeed);
        animator.SetBool(IsChasingParam, chasing);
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
        float sign = Application.isPlaying
            ? (isFacingRight ? 1f : -1f)
            : (startFacingRight ? 1f : -1f);

        // Draw forward vision cone
        Vector3 eye = transform.position + new Vector3(eyeOffset.x * sign, eyeOffset.y, 0f);
        Vector3 forward = new Vector3(sign, 0f, 0f);
        Vector3 topEdge = Quaternion.Euler(0f, 0f, visionHalfAngle) * forward * visionRange;
        Vector3 bottomEdge = Quaternion.Euler(0f, 0f, -visionHalfAngle) * forward * visionRange;

        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.85f);
        Gizmos.DrawLine(eye, eye + topEdge);
        Gizmos.DrawLine(eye, eye + bottomEdge);
        Gizmos.DrawLine(eye + topEdge, eye + bottomEdge);

        // Draw patrol bounds
        float left = Application.isPlaying
            ? leftBoundX
            : (waypointA != null && waypointB != null
                ? Mathf.Min(waypointA.position.x, waypointB.position.x)
                : transform.position.x - patrolDistance);
        float right = Application.isPlaying
            ? rightBoundX
            : (waypointA != null && waypointB != null
                ? Mathf.Max(waypointA.position.x, waypointB.position.x)
                : transform.position.x + patrolDistance);

        Gizmos.color = new Color(0.06f, 0.84f, 0.88f, 0.8f);
        Vector3 pL = new Vector3(left, transform.position.y, 0f);
        Vector3 pR = new Vector3(right, transform.position.y, 0f);
        Gizmos.DrawLine(pL, pR);
        Gizmos.DrawWireSphere(pL, 0.18f);
        Gizmos.DrawWireSphere(pR, 0.18f);
    }
}
