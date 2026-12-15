using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AI controller for floating Security Drones (Section 2.7 & Figure 4).
/// - Floats in the air (gravityScale = 0) moving in a configurable pattern (horizontal sine,
///   vertical sine, figure-eight, or between waypoints).
/// - Sweeps a downward/forward sight cone; when it spots Dr. Watt it stops, gives a short
///   warning (beep + locked targeting laser), and fires a fast lethal burst immediately.
/// - Integrates with EnemyStunHandler (IStunnable) and NoiseInvestigator (IHearNoise, canFly = true).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class DroneAI : MonoBehaviour
{
    public enum FlightPattern
    {
        HorizontalSine,
        VerticalSine,
        FigureEight,
        Waypoints
    }

    [Header("Flight Pattern")]
    [SerializeField] private FlightPattern pattern = FlightPattern.HorizontalSine;
    [SerializeField] private Transform waypointA;
    [SerializeField] private Transform waypointB;
    [SerializeField, Min(0.2f)] private float horizontalAmplitude = 4.0f;
    [SerializeField, Min(0f)] private float verticalAmplitude = 0.6f;
    [SerializeField, Min(0.1f)] private float patternSpeed = 1.6f;
    [SerializeField, Min(0.5f)] private float moveSpeed = 3.5f;

    [Header("Vision & Attack")]
    [Tooltip("Sight range below/in front of the drone (blocked by walls and platforms).")]
    [SerializeField, Min(1f)] private float visionRange = 7.5f;
    [Tooltip("Vision direction angle in degrees (-90 = straight down).")]
    [SerializeField] private float visionCenterAngle = -90f;
    [SerializeField, Range(10f, 180f)] private float visionHalfAngle = 55f;
    [Tooltip("Short warning telegraph before firing (being spotted is nearly an immediate loss).")]
    [SerializeField, Min(0.1f)] private float warningDuration = 0.45f;
    [SerializeField, Min(1)] private int burstCount = 2;
    [SerializeField, Min(0.05f)] private float burstInterval = 0.1f;
    [SerializeField, Min(5f)] private float bulletSpeed = 24f;
    [SerializeField, Min(0.2f)] private float postShotCooldown = 1.0f;
    [SerializeField] private bool killPlayerOnContact = true;

    [Header("Visuals, Projectile & Audio")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Sprite bulletSprite;
    [SerializeField] private Sprite[] hoverFrames;
    [SerializeField] private Sprite warningShootSprite;
    [SerializeField, Min(1f)] private float hoverFps = 6f;
    [SerializeField] private GameObject alertIcon;
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private Color laserWarnColor = new Color32(0xFF, 0xD6, 0x40, 0xE6);
    [SerializeField] private Color laserFireColor = new Color32(0xF2, 0x58, 0x20, 0xFF);

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private LineRenderer aimBeam;
    private IStunnable stunnable;
    private NoiseInvestigator noiseInvestigator;
    private Transform playerTransform;

    private Vector2 anchorPosition;
    private float patternTime;
    private bool headingToB = true;
    private bool isAttacking;
    private float cooldownUntil;
    private Coroutine attackRoutine;
    private bool hasKilled;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        stunnable = GetComponent<IStunnable>();
        noiseInvestigator = GetComponent<NoiseInvestigator>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        anchorPosition = transform.position;
        SetupAimBeam();

        if (alertIcon != null)
            alertIcon.SetActive(false);
    }

    private void Start()
    {
        FindPlayer();
    }

    private void SetupAimBeam()
    {
        GameObject beamObj = new GameObject("AimBeam");
        beamObj.transform.SetParent(transform, false);
        aimBeam = beamObj.AddComponent<LineRenderer>();
        aimBeam.useWorldSpace = true;
        aimBeam.positionCount = 2;
        aimBeam.startWidth = 0.06f;
        aimBeam.endWidth = 0.03f;
        aimBeam.material = new Material(Shader.Find("Sprites/Default"));
        aimBeam.startColor = laserWarnColor;
        aimBeam.endColor = laserWarnColor;
        GadgetUtility.ApplyForegroundSorting(aimBeam, 6);
        aimBeam.enabled = false;
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        if (playerTransform == null)
            FindPlayer();

        if (IsStunned())
        {
            CancelAttack();
            return;
        }

        if (IsInvestigatingNoise())
        {
            CancelAttack();
            AnimateHover();
            return;
        }

        if (!isAttacking)
        {
            AnimateHover();
            if (Time.time >= cooldownUntil && CanSeePlayer())
            {
                attackRoutine = StartCoroutine(WarningAndShootRoutine());
            }
        }
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (IsStunned())
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (IsInvestigatingNoise()) return;

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        MoveAlongPattern();
    }

    private void MoveAlongPattern()
    {
        if (pattern == FlightPattern.Waypoints && waypointA != null && waypointB != null)
        {
            Vector2 target = headingToB ? (Vector2)waypointB.position : (Vector2)waypointA.position;
            Vector2 toTarget = target - rb.position;
            if (toTarget.magnitude <= 0.25f)
            {
                headingToB = !headingToB;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                rb.linearVelocity = toTarget.normalized * moveSpeed;
            }
            return;
        }

        patternTime += Time.fixedDeltaTime * patternSpeed;
        Vector2 desired = anchorPosition;

        switch (pattern)
        {
            case FlightPattern.HorizontalSine:
                desired.x = anchorPosition.x + Mathf.Sin(patternTime) * horizontalAmplitude;
                desired.y = anchorPosition.y + Mathf.Sin(patternTime * 2f) * verticalAmplitude;
                break;
            case FlightPattern.VerticalSine:
                desired.x = anchorPosition.x + Mathf.Sin(patternTime * 2f) * (horizontalAmplitude * 0.2f);
                desired.y = anchorPosition.y + Mathf.Sin(patternTime) * Mathf.Max(1.5f, verticalAmplitude * 3f);
                break;
            case FlightPattern.FigureEight:
                desired.x = anchorPosition.x + Mathf.Sin(patternTime) * horizontalAmplitude;
                desired.y = anchorPosition.y + Mathf.Sin(patternTime * 2f) * Mathf.Max(1.0f, verticalAmplitude * 2f);
                break;
        }

        Vector2 delta = desired - rb.position;
        Vector2 vel = delta / Time.fixedDeltaTime;
        if (vel.magnitude > moveSpeed * 1.5f)
            vel = vel.normalized * (moveSpeed * 1.5f);
        rb.linearVelocity = vel;
    }

    private IEnumerator WarningAndShootRoutine()
    {
        isAttacking = true;
        if (alertIcon != null) alertIcon.SetActive(true);
        if (warningShootSprite != null && spriteRenderer != null)
            spriteRenderer.sprite = warningShootSprite;
        if (warningSound != null)
            AudioSource.PlayClipAtPoint(warningSound, transform.position, 0.85f);

        float elapsed = 0f;
        Vector2 aimDir = Vector2.down;

        while (elapsed < warningDuration)
        {
            if (IsStunned() || playerTransform == null)
            {
                CancelAttack();
                yield break;
            }

            Vector2 muzzlePos = GetMuzzlePosition();
            Vector2 toPlayer = (Vector2)playerTransform.position - muzzlePos;
            if (toPlayer.sqrMagnitude > 0.001f) aimDir = toPlayer.normalized;

            UpdateAimBeam(muzzlePos, aimDir, laserWarnColor, true);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Fire fast lethal burst immediately after warning.
        for (int i = 0; i < burstCount; i++)
        {
            if (IsStunned())
            {
                CancelAttack();
                yield break;
            }

            Vector2 muzzlePos = GetMuzzlePosition();
            if (playerTransform != null)
            {
                Vector2 toPlayer = (Vector2)playerTransform.position - muzzlePos;
                if (toPlayer.sqrMagnitude > 0.001f) aimDir = toPlayer.normalized;
            }

            UpdateAimBeam(muzzlePos, aimDir, laserFireColor, true);
            if (shootSound != null)
                AudioSource.PlayClipAtPoint(shootSound, transform.position, 0.9f);

            EnemyProjectile.Spawn(projectilePrefab, bulletSprite, muzzlePos, aimDir, bulletSpeed, transform);

            if (i + 1 < burstCount)
                yield return new WaitForSeconds(burstInterval);
        }

        if (aimBeam != null) aimBeam.enabled = false;
        if (alertIcon != null && !IsInvestigatingNoise()) alertIcon.SetActive(false);

        isAttacking = false;
        cooldownUntil = Time.time + postShotCooldown;
        attackRoutine = null;
    }

    private void CancelAttack()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }
        isAttacking = false;
        if (aimBeam != null) aimBeam.enabled = false;
        if (alertIcon != null && !IsInvestigatingNoise()) alertIcon.SetActive(false);
    }

    private void UpdateAimBeam(Vector2 origin, Vector2 dir, Color col, bool visible)
    {
        if (aimBeam == null) return;
        aimBeam.enabled = visible;
        if (!visible) return;

        Vector2 end = origin + dir * visionRange;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, visionRange);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c == bodyCollider || c.transform.IsChildOf(transform)) continue;
            end = hits[i].point;
            break;
        }

        aimBeam.startColor = col;
        aimBeam.endColor = col;
        aimBeam.SetPosition(0, origin);
        aimBeam.SetPosition(1, end);
    }

    private Vector2 GetMuzzlePosition() => (Vector2)transform.position + new Vector2(0f, -0.45f);

    private void AnimateHover()
    {
        if (spriteRenderer == null || hoverFrames == null || hoverFrames.Length == 0) return;
        int idx = Mathf.FloorToInt(Time.time * hoverFps) % hoverFrames.Length;
        if (hoverFrames[idx] != null)
            spriteRenderer.sprite = hoverFrames[idx];
    }

    private bool CanSeePlayer()
    {
        if (playerTransform == null) return false;
        Vector2 origin = transform.position;
        Vector2 target = playerTransform.position;
        Vector2 toTarget = target - origin;

        float sqrDist = toTarget.sqrMagnitude;
        if (sqrDist > visionRange * visionRange || sqrDist < 0.0001f) return false;

        float rad = visionCenterAngle * Mathf.Deg2Rad;
        Vector2 centerDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        if (Vector2.Angle(centerDir, toTarget) > visionHalfAngle) return false;

        RaycastHit2D[] hits = Physics2D.LinecastAll(origin, target);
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

    private bool IsStunned() => stunnable != null && stunnable.IsStunned;
    private bool IsInvestigatingNoise() => noiseInvestigator != null && noiseInvestigator.IsInvestigating;

    private void FindPlayer()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) playerTransform = pm.transform;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryKillPlayer(collision.collider);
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
        Vector3 pos = transform.position;
        float rad = visionCenterAngle * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
        Vector3 leftEdge = Quaternion.Euler(0f, 0f, visionHalfAngle) * dir * visionRange;
        Vector3 rightEdge = Quaternion.Euler(0f, 0f, -visionHalfAngle) * dir * visionRange;

        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.8f);
        Gizmos.DrawLine(pos, pos + leftEdge);
        Gizmos.DrawLine(pos, pos + rightEdge);
        Gizmos.DrawLine(pos + leftEdge, pos + rightEdge);

        Gizmos.color = new Color(0.06f, 0.84f, 0.88f, 0.7f);
        Vector3 center = Application.isPlaying ? (Vector3)anchorPosition : pos;
        if (pattern == FlightPattern.Waypoints && waypointA != null && waypointB != null)
            Gizmos.DrawLine(waypointA.position, waypointB.position);
        else
            Gizmos.DrawLine(center + Vector3.left * horizontalAmplitude, center + Vector3.right * horizontalAmplitude);
    }
}
