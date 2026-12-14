using System;
using UnityEngine;

/// <summary>
/// Cyan energy bolt fired by <see cref="StandingPlatformGadget"/>.
/// In flight: trigger collider, passes through enemies/player harmlessly, dissipates on solid walls/hazards.
/// On <see cref="Deploy"/>: freezes in mid-air and becomes a solid kinematic BoxCollider2D platform
/// (optionally one-way) the player can stand and jump on. Expires after a lifetime with a blink warning.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class StandingPlatformProjectile : MonoBehaviour
{
    public enum State { Flying, Platform, Dead }

    [Header("Flight")]
    [SerializeField, Min(0.1f)] private float speed = 14f;
    [SerializeField, Min(0.1f)] private float maxRange = 10f;
    [Tooltip("Size of the bolt while flying.")]
    [SerializeField] private Vector2 projectileSize = new Vector2(0.5f, 0.5f);

    [Header("Platform")]
    [SerializeField] private Vector2 platformSize = new Vector2(2.5f, 0.4f);
    [Tooltip("0 = stays until replaced.")]
    [SerializeField, Min(0f)] private float platformLifetime = 6f;
    [SerializeField, Min(0f)] private float blinkWarning = 1.2f;
    [Tooltip("Player can jump up through it from below (recommended).")]
    [SerializeField] private bool oneWay = true;

    [Header("Visuals")]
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
    private float deployedAt;

    public State CurrentState { get; private set; } = State.Flying;
    public bool IsFlying => CurrentState == State.Flying;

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
        if (effector != null) effector.enabled = false;

        EnsureVisuals();
        ApplySize(projectileSize, flyingColor);
    }

    public void Launch(Vector2 dir, Transform owner)
    {
        direction = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
        startPos = rb.position;
        transform.rotation = Quaternion.identity; // platform must stay level
        rb.linearVelocity = direction * speed;

        if (owner != null)
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(box, c, true);
    }

    /// <summary>Stop mid-air and become a solid platform.</summary>
    public void Deploy()
    {
        if (CurrentState != State.Flying) return;
        CurrentState = State.Platform;
        deployedAt = Time.time;

        rb.linearVelocity = Vector2.zero;
        box.isTrigger = false;
        box.size = platformSize;
        ApplySize(platformSize, platformColor);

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
        if (CurrentState == State.Flying && Vector2.Distance(startPos, rb.position) >= maxRange)
            Deploy(); // out of range: auto-freeze so the shot is never wasted
    }

    private void Update()
    {
        if (CurrentState != State.Platform || platformLifetime <= 0f) return;

        float remaining = platformLifetime - (Time.time - deployedAt);
        if (remaining <= 0f) { Remove(true); return; }

        bool visible = remaining > blinkWarning || Mathf.FloorToInt(remaining * 10f) % 2 == 0;
        if (body != null) body.enabled = visible;
        if (glow != null) glow.enabled = visible;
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
        if (body.sprite == null) body.sprite = GadgetUtility.Square;
        body.drawMode = SpriteDrawMode.Sliced;
        body.sortingOrder = 6;

        if (glow == null)
        {
            GameObject g = new GameObject("Glow");
            g.transform.SetParent(transform, false);
            glow = g.AddComponent<SpriteRenderer>();
        }
        if (glow.sprite == null) glow.sprite = GadgetUtility.Square;
        glow.drawMode = SpriteDrawMode.Sliced;
        glow.sortingOrder = 5;
        glow.color = glowColor;
    }

    private void ApplySize(Vector2 size, Color color)
    {
        if (body != null) { body.size = size; body.color = color; body.enabled = true; }
        if (glow != null) { glow.size = size + new Vector2(0.3f, 0.3f); glow.enabled = true; }
    }
}
