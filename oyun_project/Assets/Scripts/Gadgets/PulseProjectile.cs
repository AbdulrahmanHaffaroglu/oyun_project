using UnityEngine;

/// <summary>
/// Fast cyan electric pulse fired by <see cref="PulseGunGadget"/>.
/// Hitting an AI enemy (<see cref="IStunnable"/>) disables it for <see cref="stunDuration"/> seconds without
/// destroying it. Also flips fuseboxes (<see cref="SwitchAndBarrier"/>) permanently and triggers existing
/// <c>DisableTemporarily(float)</c> hooks (ShieldPylon, EnergyBarrier, Hazard, ...).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class PulseProjectile : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speed = 14f;
    [SerializeField, Min(0.5f)] private float maxRange = 4f;
    [SerializeField, Min(0.1f)] private float lifetime = 1.2f;
    [SerializeField, Min(0f)] private float stunDuration = 3f;
    [SerializeField, Min(0.05f)] private float radius = 0.18f;

    [Header("Sprites (Weapons Pack)")]
    [SerializeField] private Sprite[] boltFrames;
    [SerializeField, Min(1f)] private float boltFps = 12f;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Color pulseColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private GameObject impactPrefab;
    [SerializeField] private AudioClip impactSound;

    private Rigidbody2D rb;
    private CircleCollider2D circle;
    private Transform owner;
    private Vector2 startPos;
    private float launchedAt;
    private float dieAt;
    private bool spent;

    private bool HasBoltSprites => boltFrames != null && boltFrames.Length > 0;

    public float StunDuration { get => stunDuration; set => stunDuration = Mathf.Max(0f, value); }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        circle = GetComponent<CircleCollider2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        circle.isTrigger = true;
        circle.radius = radius;

        if (body == null) body = GetComponent<SpriteRenderer>();
        if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
        GadgetUtility.ApplyForegroundSorting(body, 7);

        if (HasBoltSprites)
        {
            body.sprite = boltFrames[0];
            body.color = Color.white;
            transform.localScale = Vector3.one;
        }
        else
        {
            if (body.sprite == null) body.sprite = GadgetUtility.Circle;
            body.color = pulseColor;
            transform.localScale = Vector3.one * (radius * 2.2f);
        }

        if (trail == null && !HasBoltSprites)
        {
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = radius * 1.6f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = pulseColor;
            trail.endColor = new Color(pulseColor.r, pulseColor.g, pulseColor.b, 0f);
            GadgetUtility.ApplyForegroundSorting(trail, 6);
        }
    }

    public void Launch(Vector2 dir, Transform shooter)
    {
        owner = shooter;
        startPos = rb.position;
        launchedAt = Time.time;
        dieAt = launchedAt + lifetime;

        Vector2 direction = dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right;
        if (HasBoltSprites)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            Vector3 s = transform.localScale;
            s.y = Mathf.Abs(s.y) * (Mathf.Abs(angle) > 90f ? -1f : 1f);
            transform.localScale = s;
        }

        rb.linearVelocity = direction * speed;

        if (owner != null)
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(circle, c, true);
    }

    private void Update()
    {
        if (spent) return;

        if (Time.time >= dieAt || Vector2.Distance(startPos, rb.position) >= maxRange)
        {
            Destroy(gameObject);
            return;
        }

        if (HasBoltSprites && body != null)
        {
            int idx = Mathf.FloorToInt((Time.time - launchedAt) * boltFps) % boltFrames.Length;
            body.sprite = boltFrames[idx];
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || other == null) return;
        if (owner != null && other.transform.IsChildOf(owner)) return;
        if (GadgetUtility.IsPlayer(other)) return;
        if (other.GetComponentInParent<PulseProjectile>() != null) return;
        if (other.GetComponentInParent<StandingPlatformProjectile>() != null) return;

        IStunnable stunnable = other.GetComponentInParent<IStunnable>();
        SwitchAndBarrier fuseSwitch = other.GetComponentInParent<SwitchAndBarrier>();
        bool legacyTarget = HasLegacyPulseHook(other);

        // Ignore pure trigger zones (thought zones, door triggers...) unless they react to the pulse.
        if (other.isTrigger && stunnable == null && fuseSwitch == null && !legacyTarget && !GadgetUtility.IsEnemy(other)) return;

        Vector2 hitPoint = other.ClosestPoint(transform.position);
        if (stunnable != null) stunnable.Stun(stunDuration, hitPoint);
        if (fuseSwitch != null) fuseSwitch.TriggerSwitch();

        if (legacyTarget)
        {
            GameObject target = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            target.SendMessageUpwards("DisableTemporarily", stunDuration, SendMessageOptions.DontRequireReceiver);
        }

        Impact(hitPoint);
    }

    private void Impact(Vector2 point)
    {
        spent = true;
        if (impactPrefab != null) Instantiate(impactPrefab, point, Quaternion.identity);
        if (impactSound != null) AudioSource.PlayClipAtPoint(impactSound, point, 0.7f);
        Destroy(gameObject);
    }

    /// <summary>Existing project scripts that already expose DisableTemporarily(float).</summary>
    private static bool HasLegacyPulseHook(Collider2D c)
    {
        return c.GetComponentInParent<ShieldPylon>() != null
            || c.GetComponentInParent<EnergyBarrier>() != null
            || c.GetComponentInParent<Hazard>() != null
            || c.GetComponentInParent<ElectricFloor>() != null
            || c.GetComponentInParent<CeilingCrusher>() != null;
    }
}
