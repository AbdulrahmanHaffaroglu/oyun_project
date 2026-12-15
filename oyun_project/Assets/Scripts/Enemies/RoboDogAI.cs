using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AI controller for Robo-Dogs (Section 2.7).
/// - Alternates between sleeping (charging battery) in place and walking back-and-forth to search.
/// - Has BOTH a forward view-range (when awake) AND a 360-degree proximity sense-range (active
///   even from behind and while sleeping).
/// - Fastest enemy in chase mode (near-impossible to outrun normally — avoid detection or distract
///   with a Decoy / stun with the Pulse Gun).
/// - Integrates with EnemyStunHandler (IStunnable) and NoiseInvestigator (IHearNoise).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class RoboDogAI : MonoBehaviour
{
    [Header("Patrol & Sleep Cycle")]
    [Tooltip("Optional patrol boundary A. Leave empty to auto-patrol around starting position.")]
    [SerializeField] private Transform waypointA;
    [Tooltip("Optional patrol boundary B. Leave empty to auto-patrol around starting position.")]
    [SerializeField] private Transform waypointB;
    [SerializeField, Min(0.5f)] private float patrolDistance = 4.5f;
    [SerializeField, Min(0.1f)] private float patrolSpeed = 3.2f;
    [Tooltip("Start in sleeping (charging) state.")]
    [SerializeField] private bool startSleeping = true;
    [Tooltip("If true, stays sleeping until the player enters sense-range or a Decoy wakes it.")]
    [SerializeField] private bool stayAsleepUntilDisturbed = false;
    [SerializeField, Min(0.5f)] private float sleepDuration = 4.5f;
    [SerializeField, Min(0.5f)] private float patrolDuration = 5.5f;
    [SerializeField] private bool startFacingRight = true;
    [SerializeField] private bool checkWallsAndLedges = true;

    [Header("Chase, View-Range & Sense-Range")]
    [Tooltip("Fastest chase speed in the game (faster than Dr. Watt's 8.0 run speed).")]
    [SerializeField, Min(1f)] private float chaseSpeed = 9.5f;
    [Tooltip("Forward sight distance when awake.")]
    [SerializeField, Min(0.5f)] private float viewRange = 8.5f;
    [SerializeField, Range(5f, 80f)] private float viewHalfAngle = 40f;
    [Tooltip("360-degree proximity sense radius — detects the player even from behind or while sleeping.")]
    [SerializeField, Min(0.5f)] private float senseRange = 3.5f;
    [SerializeField, Min(0.2f)] private float loseTargetDelay = 2.5f;
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.25f);

    [Header("Combat & Feedback")]
    [SerializeField] private bool killPlayerOnContact = true;
    [SerializeField] private GameObject alertIcon;
    [SerializeField] private AudioClip alertSound;
    [SerializeField] private Color normalTint = Color.white;
    [SerializeField] private Color chaseTint = new Color32(0xFF, 0xC4, 0xB0, 0xFF);

    private static readonly int SpeedParam = Animator.StringToHash("Speed");
    private static readonly int IsChasingParam = Animator.StringToHash("IsChasing");
    private static readonly int IsSleepingParam = Animator.StringToHash("IsSleeping");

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
    private bool isSleeping;
    private bool isChasing;
    private float stateTimer;
    private float lostTargetTimer;
    private bool hasKilled;

    public bool IsSleeping => isSleeping;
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

        isSleeping = startSleeping;
        stateTimer = isSleeping ? sleepDuration : patrolDuration;

        if (alertIcon != null)
            alertIcon.SetActive(false);
    }

    private void Start()
    {
        FindPlayer();
    }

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
            UpdateAnimator(0f, false, false);
            return;
        }

        // Decoy wakes a sleeping Robo-Dog and draws it away to investigate.
        if (IsInvestigatingNoise())
        {
            if (isSleeping) isSleeping = false;
            if (isChasing) StopChasing();
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
                isFacingRight = rb.linearVelocity.x > 0f;
            UpdateAnimator(Mathf.Abs(rb.linearVelocity.x), false, false);
            return;
        }

        bool sensed = CanSensePlayer();
        bool seen = !isSleeping && CanSeePlayer();

        if (sensed || seen)
        {
            if (isSleeping) isSleeping = false;
            if (!isChasing) StartChasing();
            lostTargetTimer = 0f;
        }
        else if (isChasing)
        {
            lostTargetTimer += Time.deltaTime;
            if (lostTargetTimer >= loseTargetDelay)
            {
                StopChasing();
                isSleeping = false;
                stateTimer = patrolDuration;
            }
        }
        else if (!stayAsleepUntilDisturbed)
        {
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                isSleeping = !isSleeping;
                stateTimer = isSleeping ? sleepDuration : patrolDuration;
            }
        }

        UpdateAnimator(Mathf.Abs(rb.linearVelocity.x), isChasing, isSleeping);
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (IsStunned())
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (IsInvestigatingNoise()) return;

        if (isChasing && playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.15f)
            {
                float dir = Mathf.Sign(dx);
                ApplyFacing(dir > 0f);

                if (checkWallsAndLedges && (!HasGroundAhead(dir) || HasWallAhead(dir)))
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                else
                    rb.linearVelocity = new Vector2(dir * chaseSpeed, rb.linearVelocity.y);
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            return;
        }

        if (isSleeping)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        // Patrol search walk
        float patrolDir = isFacingRight ? 1f : -1f;
        bool reachedBound = (isFacingRight && transform.position.x >= rightBoundX) ||
                            (!isFacingRight && transform.position.x <= leftBoundX);
        bool blocked = checkWallsAndLedges && (HasWallAhead(patrolDir) || !HasGroundAhead(patrolDir));

        if (reachedBound || blocked)
        {
            ApplyFacing(!isFacingRight);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(patrolDir * patrolSpeed, rb.linearVelocity.y);
    }

    private void StartChasing()
    {
        isChasing = true;
        lostTargetTimer = 0f;

        if (alertIcon != null)
            alertIcon.SetActive(true);

        if (spriteRenderer != null)
            spriteRenderer.color = chaseTint;

        if (alertSound != null)
            AudioSource.PlayClipAtPoint(alertSound, transform.position, 0.9f);
    }

    private void StopChasing()
    {
        isChasing = false;
        lostTargetTimer = 0f;

        if (alertIcon != null && !IsInvestigatingNoise())
            alertIcon.SetActive(false);

        if (spriteRenderer != null)
            spriteRenderer.color = normalTint;
    }

    private bool CanSensePlayer()
    {
        if (playerTransform == null) return false;
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, eyeOffset.y);
        Vector2 target = (Vector2)playerTransform.position;
        if ((target - origin).sqrMagnitude > senseRange * senseRange) return false;
        return HasClearLineOfSight(origin, target);
    }

    private bool CanSeePlayer()
    {
        if (playerTransform == null) return false;
        Vector2 facing = isFacingRight ? Vector2.right : Vector2.left;
        Vector2 origin = (Vector2)transform.position + new Vector2(eyeOffset.x * facing.x, eyeOffset.y);
        Vector2 target = (Vector2)playerTransform.position;
        Vector2 toTarget = target - origin;

        float sqrDist = toTarget.sqrMagnitude;
        if (sqrDist > viewRange * viewRange || sqrDist < 0.0001f) return false;
        if (Vector2.Angle(facing, toTarget) > viewHalfAngle) return false;

        return HasClearLineOfSight(origin, target);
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

    private void UpdateAnimator(float speed, bool chasing, bool sleeping)
    {
        if (animator == null) return;
        animator.SetFloat(SpeedParam, speed);
        animator.SetBool(IsChasingParam, chasing);
        animator.SetBool(IsSleepingParam, sleeping);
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

        Vector3 eye = transform.position + new Vector3(eyeOffset.x * sign, eyeOffset.y, 0f);

        // 360-degree sense-range (burgundy/red)
        Gizmos.color = new Color(0.85f, 0.18f, 0.30f, 0.85f);
        Gizmos.DrawWireSphere(eye, senseRange);

        // Forward view-range cone (orange)
        Vector3 forward = new Vector3(sign, 0f, 0f);
        Vector3 topEdge = Quaternion.Euler(0f, 0f, viewHalfAngle) * forward * viewRange;
        Vector3 bottomEdge = Quaternion.Euler(0f, 0f, -viewHalfAngle) * forward * viewRange;
        Gizmos.color = new Color(0.95f, 0.54f, 0.12f, 0.85f);
        Gizmos.DrawLine(eye, eye + topEdge);
        Gizmos.DrawLine(eye, eye + bottomEdge);
        Gizmos.DrawLine(eye + topEdge, eye + bottomEdge);

        // Patrol span (cyan)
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

        Gizmos.color = new Color(0.06f, 0.84f, 0.88f, 0.75f);
        Gizmos.DrawLine(new Vector3(left, transform.position.y, 0f), new Vector3(right, transform.position.y, 0f));
    }
}
