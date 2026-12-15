using System.Collections;
using UnityEngine;

/// <summary>
/// AI controller for T2 - Ceiling Swivel Turret (Figure 4 & Section 2.7).
/// - Fixed to the ceiling: a ball mount with twin barrels sweeps a cone below it.
/// - Covers open floor below, cannot see directly overhead (climb ceiling / use slow turn to pass).
/// - Beeps and flashes a warning beam before firing twin projectiles.
/// - Can be disabled for 3 seconds with the Pulse Gun via EnemyStunHandler (IStunnable).
/// </summary>
[DisallowMultipleComponent]
public class CeilingSwivelTurretAI : MonoBehaviour
{
    [Header("Swivel Sweep (Below Ceiling)")]
    [Tooltip("Child transform holding the rotating ball head & twin barrels.")]
    [SerializeField] private Transform swivelHead;
    [Tooltip("Sweep angle limits relative to straight down (0 = straight down, -60 = left, +60 = right).")]
    [SerializeField, Range(-80f, 0f)] private float minSweepAngle = -60f;
    [SerializeField, Range(0f, 80f)] private float maxSweepAngle = 60f;
    [SerializeField, Min(5f)] private float sweepSpeedDegrees = 35f;
    [SerializeField, Min(0f)] private float endPauseDuration = 0.35f;

    [Header("Detection & Firing")]
    [SerializeField, Min(1f)] private float visionRange = 9.0f;
    [Tooltip("Half-angle of the active scanner beam around the barrels' current direction.")]
    [SerializeField, Range(4f, 35f)] private float beamHalfAngle = 14f;
    [Tooltip("Warning beep duration before shooting so the player has time to move.")]
    [SerializeField, Min(0.15f)] private float warningDuration = 0.65f;
    [SerializeField, Min(5f)] private float bulletSpeed = 18f;
    [SerializeField, Min(0.2f)] private float reloadCooldown = 1.1f;
    [Tooltip("Lateral spacing between the twin barrels in world units.")]
    [SerializeField, Min(0.05f)] private float twinBarrelSpacing = 0.28f;
    [SerializeField, Min(0.1f)] private float barrelLength = 0.65f;

    [Header("Visuals, Projectile & Audio")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Sprite bulletSprite;
    [SerializeField] private SpriteRenderer headRenderer;
    [SerializeField] private Sprite headIdleSprite;
    [SerializeField] private Sprite headWarnSprite;
    [SerializeField] private Sprite headShootSprite;
    [SerializeField] private AudioClip warningBeepSound;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private Color scanBeamColor = new Color32(0xF2, 0x58, 0x20, 0x80);
    [SerializeField] private Color warnBeamColor = new Color32(0xFF, 0xD6, 0x40, 0xEE);

    private Collider2D bodyCollider;
    private IStunnable stunnable;
    private LineRenderer scanBeam;
    private Transform playerTransform;

    private float currentAngle;
    private float sweepDirection = 1f;
    private float endPauseTimer;
    private bool isFiringSequence;
    private float cooldownUntil;
    private Coroutine fireRoutine;

    private void Awake()
    {
        bodyCollider = GetComponent<Collider2D>();
        stunnable = GetComponent<IStunnable>();

        if (swivelHead == null)
            swivelHead = transform.Find("SwivelHead");

        if (headRenderer == null && swivelHead != null)
            headRenderer = swivelHead.GetComponent<SpriteRenderer>();

        currentAngle = (minSweepAngle + maxSweepAngle) * 0.5f;
        ApplyHeadAngle(currentAngle);
        SetupScanBeam();
    }

    private void Start()
    {
        FindPlayer();
    }

    private void SetupScanBeam()
    {
        GameObject beamObj = new GameObject("ScannerBeam");
        beamObj.transform.SetParent(transform, false);
        scanBeam = beamObj.AddComponent<LineRenderer>();
        scanBeam.useWorldSpace = true;
        scanBeam.positionCount = 2;
        scanBeam.startWidth = 0.05f;
        scanBeam.endWidth = 0.025f;
        scanBeam.material = new Material(Shader.Find("Sprites/Default"));
        GadgetUtility.ApplyForegroundSorting(scanBeam, 4);
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        if (playerTransform == null)
            FindPlayer();

        if (IsStunned())
        {
            CancelFiring();
            if (scanBeam != null) scanBeam.enabled = false;
            SetHeadSprite(headIdleSprite);
            return;
        }

        if (isFiringSequence) return;

        // Sweep ball head back and forth below the ceiling.
        if (endPauseTimer > 0f)
        {
            endPauseTimer -= Time.deltaTime;
        }
        else
        {
            currentAngle += sweepDirection * sweepSpeedDegrees * Time.deltaTime;
            if (currentAngle >= maxSweepAngle)
            {
                currentAngle = maxSweepAngle;
                sweepDirection = -1f;
                endPauseTimer = endPauseDuration;
            }
            else if (currentAngle <= minSweepAngle)
            {
                currentAngle = minSweepAngle;
                sweepDirection = 1f;
                endPauseTimer = endPauseDuration;
            }
        }

        ApplyHeadAngle(currentAngle);
        SetHeadSprite(headIdleSprite);

        Vector2 origin = GetPivotWorldPos();
        Vector2 dir = AngleToDownwardDirection(currentAngle);
        UpdateBeam(origin, dir, scanBeamColor, true);

        if (Time.time >= cooldownUntil && IsPlayerInCurrentSweep(origin, dir))
        {
            fireRoutine = StartCoroutine(WarnAndFireRoutine());
        }
    }

    private IEnumerator WarnAndFireRoutine()
    {
        isFiringSequence = true;
        SetHeadSprite(headWarnSprite);
        if (warningBeepSound != null)
            AudioSource.PlayClipAtPoint(warningBeepSound, transform.position, 0.85f);

        float elapsed = 0f;
        while (elapsed < warningDuration)
        {
            if (IsStunned())
            {
                CancelFiring();
                yield break;
            }

            // Gently track player within the legal downward sweep cone (never overhead).
            if (playerTransform != null)
            {
                Vector2 toPlayer = (Vector2)playerTransform.position - GetPivotWorldPos();
                if (toPlayer.y < -0.1f)
                {
                    float targetAngle = Mathf.Clamp(
                        Mathf.Atan2(toPlayer.x, -toPlayer.y) * Mathf.Rad2Deg,
                        minSweepAngle,
                        maxSweepAngle);
                    currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, sweepSpeedDegrees * 2.2f * Time.deltaTime);
                    ApplyHeadAngle(currentAngle);
                }
            }

            Vector2 origin = GetPivotWorldPos();
            Vector2 dir = AngleToDownwardDirection(currentAngle);
            bool flash = Mathf.FloorToInt(elapsed * 16f) % 2 == 0;
            UpdateBeam(origin, dir, flash ? warnBeamColor : scanBeamColor, true);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (IsStunned())
        {
            CancelFiring();
            yield break;
        }

        // Fire twin barrels!
        SetHeadSprite(headShootSprite);
        if (shootSound != null)
            AudioSource.PlayClipAtPoint(shootSound, transform.position, 0.9f);

        Vector2 fireOrigin = GetPivotWorldPos();
        Vector2 fireDir = AngleToDownwardDirection(currentAngle);
        Vector2 perp = new Vector2(-fireDir.y, fireDir.x);

        Vector2 leftBarrel = fireOrigin + fireDir * barrelLength - perp * (twinBarrelSpacing * 0.5f);
        Vector2 rightBarrel = fireOrigin + fireDir * barrelLength + perp * (twinBarrelSpacing * 0.5f);

        EnemyProjectile.Spawn(projectilePrefab, bulletSprite, leftBarrel, fireDir, bulletSpeed, transform);
        EnemyProjectile.Spawn(projectilePrefab, bulletSprite, rightBarrel, fireDir, bulletSpeed, transform);

        yield return new WaitForSeconds(0.14f);

        SetHeadSprite(headIdleSprite);
        cooldownUntil = Time.time + reloadCooldown;
        isFiringSequence = false;
        fireRoutine = null;
    }

    private void CancelFiring()
    {
        if (fireRoutine != null)
        {
            StopCoroutine(fireRoutine);
            fireRoutine = null;
        }
        isFiringSequence = false;
    }

    private bool IsPlayerInCurrentSweep(Vector2 origin, Vector2 sweepDir)
    {
        if (playerTransform == null) return false;
        Vector2 target = playerTransform.position;
        Vector2 toTarget = target - origin;

        // Blind spot overhead: cannot see above the ceiling mount.
        if (toTarget.y >= -0.15f) return false;

        float sqrDist = toTarget.sqrMagnitude;
        if (sqrDist > visionRange * visionRange || sqrDist < 0.0001f) return false;
        if (Vector2.Angle(sweepDir, toTarget) > beamHalfAngle) return false;

        RaycastHit2D[] hits = Physics2D.LinecastAll(origin, target);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c == bodyCollider || c.transform.IsChildOf(transform)) continue;
            if (c.transform == playerTransform || c.transform.IsChildOf(playerTransform)) continue;
            return false;
        }
        return true;
    }

    private void UpdateBeam(Vector2 origin, Vector2 dir, Color col, bool visible)
    {
        if (scanBeam == null) return;
        scanBeam.enabled = visible;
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

        scanBeam.startColor = col;
        scanBeam.endColor = col;
        scanBeam.SetPosition(0, origin);
        scanBeam.SetPosition(1, end);
    }

    private Vector2 GetPivotWorldPos() => swivelHead != null ? (Vector2)swivelHead.position : (Vector2)transform.position;

    private static Vector2 AngleToDownwardDirection(float offsetDeg)
    {
        float worldRad = (-90f + offsetDeg) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(worldRad), Mathf.Sin(worldRad));
    }

    private void ApplyHeadAngle(float offsetDeg)
    {
        if (swivelHead != null)
            swivelHead.localRotation = Quaternion.Euler(0f, 0f, offsetDeg);
    }

    private void SetHeadSprite(Sprite s)
    {
        if (headRenderer != null && s != null)
            headRenderer.sprite = s;
    }

    private bool IsStunned() => stunnable != null && stunnable.IsStunned;

    private void FindPlayer()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) playerTransform = pm.transform;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = swivelHead != null ? swivelHead.position : transform.position;
        Vector3 leftDir = AngleToDownwardDirection(minSweepAngle);
        Vector3 rightDir = AngleToDownwardDirection(maxSweepAngle);

        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.85f);
        Gizmos.DrawLine(origin, origin + leftDir * visionRange);
        Gizmos.DrawLine(origin, origin + rightDir * visionRange);
        Gizmos.DrawLine(origin + leftDir * visionRange, origin + rightDir * visionRange);
    }
}
