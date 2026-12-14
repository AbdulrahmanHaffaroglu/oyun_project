using UnityEngine;

/// <summary>
/// Fast cyan electric pulse fired by <see cref="PulseGunGadget"/>.
/// Hitting an AI enemy (<see cref="IStunnable"/>) disables it for <see cref="stunDuration"/> seconds without
/// destroying it. Also triggers the project's existing <c>DisableTemporarily(float)</c> hooks (ShieldPylon,
/// EnergyBarrier, Hazard, ...). Dissipates on solid walls.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class PulseProjectile : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speed = 24f;
    [SerializeField, Min(0.1f)] private float lifetime = 1.2f;
    [SerializeField, Min(0f)] private float stunDuration = 3f;
    [SerializeField, Min(0.05f)] private float radius = 0.18f;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Color pulseColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private GameObject impactPrefab;
    [SerializeField] private AudioClip impactSound;

    private Rigidbody2D rb;
    private CircleCollider2D circle;
    private Transform owner;
    private float dieAt;
    private bool spent;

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
        if (body.sprite == null) body.sprite = GadgetUtility.Circle;
        body.color = pulseColor;
        body.sortingOrder = 7;
        transform.localScale = Vector3.one * (radius * 2.2f);

        if (trail == null)
        {
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = radius * 1.6f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = pulseColor;
            trail.endColor = new Color(pulseColor.r, pulseColor.g, pulseColor.b, 0f);
            trail.sortingOrder = 6;
        }
    }

    public void Launch(Vector2 dir, Transform shooter)
    {
        owner = shooter;
        dieAt = Time.time + lifetime;
        rb.linearVelocity = (dir.sqrMagnitude > 0f ? dir.normalized : Vector2.right) * speed;

        if (owner != null)
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(circle, c, true);
    }

    private void Update()
    {
        if (!spent && Time.time >= dieAt) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || other == null) return;
        if (owner != null && other.transform.IsChildOf(owner)) return;
        if (GadgetUtility.IsPlayer(other)) return;
        if (other.GetComponentInParent<PulseProjectile>() != null) return;
        if (other.GetComponentInParent<StandingPlatformProjectile>() != null) return;

        IStunnable stunnable = other.GetComponentInParent<IStunnable>();
        bool legacyTarget = HasLegacyPulseHook(other);

        // Ignore pure trigger zones (thought zones, door triggers...) unless they react to the pulse.
        if (other.isTrigger && stunnable == null && legacyTarget == false && !GadgetUtility.IsEnemy(other)) return;

        Vector2 hitPoint = other.ClosestPoint(transform.position);
        if (stunnable != null) stunnable.Stun(stunDuration, hitPoint);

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
