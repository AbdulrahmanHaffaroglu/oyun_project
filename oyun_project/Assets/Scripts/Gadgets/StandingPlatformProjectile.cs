using System;
using UnityEngine;

/// <summary>
/// Cyan energy bolt fired by <see cref="StandingPlatformGadget"/>.
/// In flight: trigger collider, passes through enemies/player harmlessly, dissipates on solid walls/hazards.
/// On <see cref="Deploy"/>: freezes in mid-air and becomes a solid kinematic BoxCollider2D platform
/// (optionally one-way) the player can stand and jump on. Expires after a lifetime with a fading animation.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class StandingPlatformProjectile : MonoBehaviour
{
    public enum State { Flying, Platform, Dead }

    [Header("Flight")]
    [SerializeField, Min(0.1f)] private float speed = 10f;
    [SerializeField, Min(0.1f)] private float maxRange = 10f;
    [Tooltip("Size of the bolt while flying.")]
    [SerializeField] private Vector2 projectileSize = new Vector2(0.5f, 0.25f);

    [Header("Platform")]
    [SerializeField] private Vector2 platformSize = new Vector2(2f, 0.25f);
    [Tooltip("Top 8 px of the 64x16 @ 32 PPU sprite (+0.125 y).")]
    [SerializeField] private Vector2 platformColliderOffset = new Vector2(0f, 0.125f);
    [Tooltip("0 = stays until replaced.")]
    [SerializeField, Min(0f)] private float platformLifetime = 5f;
    [SerializeField, Min(0f)] private float formDuration = 0.15f;
    [SerializeField, Min(0f)] private float blinkWarning = 1f;
    [Tooltip("Player can jump up through it from below (recommended).")]
    [SerializeField] private bool oneWay = true;

    [Header("Sprites (Weapons Pack)")]
    [SerializeField] private Sprite[] bulletFrames;
    [SerializeField, Min(1f)] private float bulletFps = 10f;
    [SerializeField] private Sprite[] formFrames;
    [SerializeField] private Sprite activeSprite;
    [SerializeField] private Sprite[] fadingFrames;
    [SerializeField, Min(1f)] private float fadingFps = 8f;

    [Header("Fallback Visuals (when no sprites assigned)")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private Color flyingColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private Color platformColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private Color glowColor = new Color32(0x0F, 0xD6, 0xE0, 0x55);

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip deploySound;
    [SerializeField] private AudioClip dissipateSound;

    private Rigidbody2D rb;
    private BoxCollider2D box;
    private PlatformEffector2D effector;
    private Vector2 startPos;
    private Vector2 direction = Vector2.right;
    private float targetDistance;
    private float launchedAt;
    private float deployedAt;

    public State CurrentState { get; private set; } = State.Flying;
    public bool IsFlying => CurrentState == State.Flying;

    private bool HasSprites =>
        (bulletFrames != null && bulletFrames.Length > 0) ||
        (formFrames != null && formFrames.Length > 0) ||
        activeSprite != null ||
        (fadingFrames != null && fadingFrames.Length > 0);

    /// <summary>Raised when this object is destroyed (dissipated, expired or replaced).</summary>
    public event Action<StandingPlatformProjectile> Removed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        effector = GetComponent<PlatformEffector2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        box.isTrigger = true;
        box.size = projectileSize;
        box.offset = Vector2.zero;
        if (effector != null) effector.enabled = false;

        EnsureVisuals();
        ApplyVisualMode(projectileSize, flyingColor);
    }

    public void Launch(Vector2 dir, Transform owner) => Launch(dir, owner, maxRange);

    public void Launch(Vector2 dir, Transform owner, float stopDistance)
    {
        direction = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
        startPos = rb.position;
        targetDistance = Mathf.Clamp(stopDistance, 0f, maxRange);
        launchedAt = Time.time;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 s = transform.localScale;
        s.y = Mathf.Abs(s.y) * (Mathf.Abs(angle) > 90f ? -1f : 1f);
        transform.localScale = s;

        rb.linearVelocity = direction * speed;

        if (owner != null)
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(box, c, true);

        if (targetDistance <= 0.05f)
        {
            Vector2 stopPos = startPos + direction * targetDistance;
            rb.position = stopPos;
            transform.position = stopPos;
            Deploy();
        }
    }

    /// <summary>Stop mid-air and become a solid platform.</summary>
    public void Deploy()
    {
        if (CurrentState != State.Flying) return;
        CurrentState = State.Platform;
        deployedAt = Time.time;

        transform.rotation = Quaternion.identity;
        Vector3 s = transform.localScale;
        s.y = Mathf.Abs(s.y);
        transform.localScale = s;

        rb.linearVelocity = Vector2.zero;
        box.isTrigger = false;
        box.size = platformSize;
        box.offset = platformColliderOffset;
        ApplyVisualMode(platformSize, platformColor);

        if (oneWay)
        {
            if (effector == null) effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.enabled = true;
            box.usedByEffector = true;
        }

        // Owner collisions were ignored for flight; re-enable so the player can stand on it.
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null)
            foreach (Collider2D c in player.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(box, c, false);

        if (deploySound != null) AudioSource.PlayClipAtPoint(deploySound, transform.position, 0.7f);
    }

    /// <summary>Remove immediately (replaced by a newer platform, or hit a wall).</summary>
    public void Remove(bool playSound = false)
    {
        if (CurrentState == State.Dead) return;
        CurrentState = State.Dead;
        if (playSound && dissipateSound != null) AudioSource.PlayClipAtPoint(dissipateSound, transform.position, 0.6f);
        Removed?.Invoke(this);
        Destroy(gameObject);
    }

    private void FixedUpdate()
    {
        if (CurrentState != State.Flying) return;

        float travelled = Vector2.Distance(startPos, rb.position);
        float step = speed * Time.fixedDeltaTime;
        if (travelled + step >= targetDistance)
        {
            Vector2 stopPos = startPos + direction * targetDistance;
            rb.position = stopPos;
            transform.position = stopPos;
            Deploy();
        }
    }

    private void Update()
    {
        if (CurrentState == State.Flying)
        {
            if (body != null && bulletFrames != null && bulletFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt((Time.time - launchedAt) * bulletFps) % bulletFrames.Length;
                body.sprite = bulletFrames[idx];
            }
            return;
        }

        if (CurrentState != State.Platform) return;

        float elapsed = Time.time - deployedAt;
        if (platformLifetime > 0f && elapsed >= platformLifetime)
        {
            Remove(true);
            return;
        }

        UpdatePlatformVisual(elapsed);
    }

    private void UpdatePlatformVisual(float elapsed)
    {
        if (body == null) return;

        // 1. Forming animation (0.15 s)
        if (formFrames != null && formFrames.Length > 0 && formDuration > 0f && elapsed < formDuration)
        {
            int idx = Mathf.Clamp(Mathf.FloorToInt(elapsed / formDuration * formFrames.Length), 0, formFrames.Length - 1);
            body.sprite = formFrames[idx];
            body.enabled = true;
            return;
        }

        // 2. Fading / blink during last second
        float remaining = platformLifetime > 0f ? platformLifetime - elapsed : float.MaxValue;
        if (remaining <= blinkWarning)
        {
            if (fadingFrames != null && fadingFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt(elapsed * fadingFps) % fadingFrames.Length;
                body.sprite = fadingFrames[idx];
                body.enabled = true;
            }
            else
            {
                bool visible = Mathf.FloorToInt(remaining * 10f) % 2 == 0;
                body.enabled = visible;
                if (glow != null) glow.enabled = visible;
            }
            return;
        }

        // 3. Steady active platform
        if (activeSprite != null) body.sprite = activeSprite;
        body.enabled = true;
        if (glow != null && !HasSprites) glow.enabled = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (CurrentState != State.Flying || other == null) return;

        // Pass straight through enemies and the player, and ignore non-solid trigger zones.
        if (GadgetUtility.IsEnemy(other) || GadgetUtility.IsPlayer(other)) return;
        if (other.GetComponentInParent<StandingPlatformProjectile>() != null) return;

        bool isHazard = other.GetComponentInParent<Hazard>() != null || other.GetComponentInParent<Spike>() != null;
        if (other.isTrigger && !isHazard) return;

        // Solid level geometry or hazard: dissipate.
        Remove(true);
    }

    private void EnsureVisuals()
    {
        if (body == null)
        {
            body = GetComponent<SpriteRenderer>();
            if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
        }
        if (!HasSprites && body.sprite == null) body.sprite = GadgetUtility.Square;
        GadgetUtility.ApplyForegroundSorting(body, 6);

        if (!HasSprites)
        {
            if (glow == null)
            {
                GameObject g = new GameObject("Glow");
                g.transform.SetParent(transform, false);
                glow = g.AddComponent<SpriteRenderer>();
            }
            if (glow.sprite == null) glow.sprite = GadgetUtility.Square;
            glow.drawMode = SpriteDrawMode.Sliced;
            GadgetUtility.ApplyForegroundSorting(glow, 5);
            glow.color = glowColor;
        }
    }

    private void ApplyVisualMode(Vector2 size, Color fallbackColor)
    {
        if (HasSprites)
        {
            if (body != null)
            {
                body.drawMode = SpriteDrawMode.Simple;
                body.color = Color.white;
                body.enabled = true;
            }
            if (glow != null) glow.enabled = false;
        }
        else
        {
            if (body != null)
            {
                body.drawMode = SpriteDrawMode.Sliced;
                body.size = size;
                body.color = fallbackColor;
                body.enabled = true;
            }
            if (glow != null)
            {
                glow.size = size + new Vector2(0.3f, 0.3f);
                glow.enabled = true;
            }
        }
    }
}
