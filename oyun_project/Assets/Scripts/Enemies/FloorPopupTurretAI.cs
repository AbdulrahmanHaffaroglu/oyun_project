using System.Collections;
using UnityEngine;

/// <summary>
/// AI controller for T3 - Floor Pop-up Turret (Figure 4 & Section 2.7).
/// - Stays flat as a closed floor hatch until the player steps near.
/// - Rises up, flashes a warning beep + aim line, fires a burst, then enters a clear reload/retract
///   window so the player can trigger it from a distance and cross safely while it reloads.
/// - Can be disabled for 3 seconds with the Pulse Gun via EnemyStunHandler (IStunnable).
/// </summary>
[DisallowMultipleComponent]
public class FloorPopupTurretAI : MonoBehaviour
{
    public enum State
    {
        Closed,
        Rising,
        Warning,
        Firing,
        Reloading
    }

    [Header("Trigger & Timing")]
    [Tooltip("Proximity distance at which the hidden floor hatch pops up.")]
    [SerializeField, Min(1f)] private float triggerRange = 5.5f;
    [SerializeField, Min(0.5f)] private float verticalTolerance = 3.5f;
    [SerializeField, Min(0.1f)] private float riseDuration = 0.35f;
    [Tooltip("Warning beep duration before shooting so the player can react.")]
    [SerializeField, Min(0.15f)] private float warningDuration = 0.65f;
    [SerializeField, Min(1)] private int burstCount = 2;
    [SerializeField, Min(0.05f)] private float burstInterval = 0.14f;
    [SerializeField, Min(5f)] private float bulletSpeed = 16f;
    [Tooltip("Safe reload window after firing during which the player can cross.")]
    [SerializeField, Min(0.5f)] private float reloadDuration = 2.0f;

    [Header("Visuals, Projectile & Audio")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Sprite bulletSprite;
    [SerializeField] private Sprite closedHatchSprite;
    [SerializeField] private Sprite risingDomeSprite;
    [SerializeField] private Sprite warnDomeSprite;
    [SerializeField] private Sprite shootDomeSprite;
    [SerializeField] private AudioClip warningBeepSound;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private Vector2 muzzleLocalOffset = new Vector2(0.06f, 0.01f);
    [SerializeField] private Color warnBeamColor = new Color32(0xFF, 0xD6, 0x40, 0xE6);

    private SpriteRenderer spriteRenderer;
    private Collider2D bodyCollider;
    private IStunnable stunnable;
    private LineRenderer aimBeam;
    private Transform playerTransform;

    private State currentState = State.Closed;
    private Coroutine sequenceRoutine;
    private bool facingRight = true;

    public State CurrentState => currentState;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        bodyCollider = GetComponent<Collider2D>();
        stunnable = GetComponent<IStunnable>();

        SetSprite(closedHatchSprite);
        SetupAimBeam();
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
        aimBeam.startWidth = 0.05f;
        aimBeam.endWidth = 0.025f;
        aimBeam.material = new Material(Shader.Find("Sprites/Default"));
        aimBeam.startColor = warnBeamColor;
        aimBeam.endColor = warnBeamColor;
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
            CancelSequence();
            return;
        }

        if (currentState == State.Closed && IsPlayerInTriggerRange())
        {
            sequenceRoutine = StartCoroutine(PopupAndFireRoutine());
        }
    }

    private IEnumerator PopupAndFireRoutine()
    {
        // 1. Rise out of the floor hatch
        currentState = State.Rising;
        FacePlayer();
        SetSprite(risingDomeSprite);
        yield return new WaitForSeconds(riseDuration);

        if (IsStunned()) { CancelSequence(); yield break; }

        // 2. Warning beep + aim line
        currentState = State.Warning;
        SetSprite(warnDomeSprite);
        if (warningBeepSound != null)
            AudioSource.PlayClipAtPoint(warningBeepSound, transform.position, 0.85f);

        float elapsed = 0f;
        Vector2 fireDir = facingRight ? Vector2.right : Vector2.left;

        while (elapsed < warningDuration)
        {
            if (IsStunned()) { CancelSequence(); yield break; }

            FacePlayer();
            Vector2 muzzle = GetMuzzleWorldPos();
            if (playerTransform != null)
            {
                Vector2 toPlayer = (Vector2)playerTransform.position - muzzle;
                if (toPlayer.sqrMagnitude > 0.001f) fireDir = toPlayer.normalized;
            }

            UpdateBeam(muzzle, fireDir, true);
            elapsed += Time.deltaTime;
            yield return null;
        }

        // 3. Fire burst
        currentState = State.Firing;
        for (int i = 0; i < burstCount; i++)
        {
            if (IsStunned()) { CancelSequence(); yield break; }

            SetSprite(shootDomeSprite);
            Vector2 muzzle = GetMuzzleWorldPos();
            if (playerTransform != null)
            {
                Vector2 toPlayer = (Vector2)playerTransform.position - muzzle;
                if (toPlayer.sqrMagnitude > 0.001f) fireDir = toPlayer.normalized;
            }

            if (shootSound != null)
                AudioSource.PlayClipAtPoint(shootSound, transform.position, 0.9f);

            EnemyProjectile.Spawn(projectilePrefab, bulletSprite, muzzle, fireDir, bulletSpeed, transform);

            if (i + 1 < burstCount)
            {
                yield return new WaitForSeconds(burstInterval);
                SetSprite(warnDomeSprite);
            }
        }

        if (aimBeam != null) aimBeam.enabled = false;
        yield return new WaitForSeconds(0.15f);

        // 4. Retract & Reload window (safe for player to cross)
        currentState = State.Reloading;
        SetSprite(risingDomeSprite);
        yield return new WaitForSeconds(0.25f);
        SetSprite(closedHatchSprite);

        yield return new WaitForSeconds(Mathf.Max(0.1f, reloadDuration - 0.25f));

        currentState = State.Closed;
        sequenceRoutine = null;
    }

    private void CancelSequence()
    {
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
        }
        if (aimBeam != null) aimBeam.enabled = false;
        currentState = State.Closed;
        SetSprite(closedHatchSprite);
    }

    private void FacePlayer()
    {
        if (playerTransform == null) return;
        float dx = playerTransform.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.1f)
        {
            facingRight = dx > 0f;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (facingRight ? 1f : -1f);
            transform.localScale = s;
        }
    }

    private Vector2 GetMuzzleWorldPos()
    {
        return transform.TransformPoint(muzzleLocalOffset);
    }

    private bool IsPlayerInTriggerRange()
    {
        if (playerTransform == null) return false;
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.25f);
        Vector2 target = playerTransform.position;
        Vector2 delta = target - origin;

        if (delta.sqrMagnitude > triggerRange * triggerRange) return false;
        if (Mathf.Abs(delta.y) > verticalTolerance) return false;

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

    private void UpdateBeam(Vector2 origin, Vector2 dir, bool visible)
    {
        if (aimBeam == null) return;
        aimBeam.enabled = visible;
        if (!visible) return;

        float dist = triggerRange + 2.5f;
        Vector2 end = origin + dir * dist;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, dist);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (c == bodyCollider || c.transform.IsChildOf(transform)) continue;
            end = hits[i].point;
            break;
        }

        aimBeam.SetPosition(0, origin);
        aimBeam.SetPosition(1, end);
    }

    private void SetSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null)
            spriteRenderer.sprite = s;
    }

    private bool IsStunned() => stunnable != null && stunnable.IsStunned;

    private void FindPlayer()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) playerTransform = pm.transform;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.75f);
        Gizmos.DrawWireSphere(transform.position, triggerRange);
    }
}
