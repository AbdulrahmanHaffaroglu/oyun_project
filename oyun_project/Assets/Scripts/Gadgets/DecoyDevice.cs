using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small physical cyan gadget thrown by <see cref="DecoyGadget"/>. Flies on a gravity arc, and after landing
/// (or a short fuse) emits periodic sound pulses. Every <see cref="IHearNoise"/> enemy inside
/// <see cref="noiseRadius"/> is told to investigate until the decoy expires. Being a dynamic Rigidbody2D it
/// also presses the project's existing DecoyPlate switches.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class DecoyDevice : MonoBehaviour
{
    [Header("Noise")]
    [SerializeField, Min(0.5f)] private float noiseRadius = 8f;
    [SerializeField, Min(0.1f)] private float pulseInterval = 0.75f;
    [Tooltip("Seconds the decoy keeps making noise once activated.")]
    [SerializeField, Min(0.5f)] private float activeDuration = 5.5f;
    [Tooltip("Activates after this many seconds even if it never lands.")]
    [SerializeField, Min(0f)] private float fuseTime = 1.2f;
    [SerializeField] private LayerMask listenerMask = ~0;

    [Header("Physics")]
    [SerializeField, Min(0.05f)] private float radius = 0.22f;
    [SerializeField, Min(0f)] private float gravityScale = 2f;

    [Header("Visuals & Audio")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Color decoyColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private Color idleColor = new Color32(0x17, 0x4F, 0x80, 0xFF);
    [SerializeField, Min(0.1f)] private float ringDuration = 0.6f;
    [SerializeField] private AudioClip pulseSound;
    [SerializeField, Range(0f, 1f)] private float pulseVolume = 0.5f;

    private Rigidbody2D rb;
    private CircleCollider2D circle;
    private Transform owner;
    private bool activated;
    private float expiresAt;
    private float launchedAt;
    private readonly List<Collider2D> hits = new List<Collider2D>(16);
    private Material ringMaterial;

    public bool IsActive => activated && Time.time < expiresAt;
    public float NoiseRadius => noiseRadius;
    public float GravityScale => gravityScale;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        circle = GetComponent<CircleCollider2D>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravityScale;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        circle.radius = radius;
        circle.isTrigger = false;

        if (body == null) body = GetComponent<SpriteRenderer>();
        if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
        if (body.sprite == null) body.sprite = GadgetUtility.Circle;
        body.color = idleColor;
        body.sortingOrder = 6;
        if (body.sprite == GadgetUtility.Circle) transform.localScale = Vector3.one * (radius * 2f);
    }

    public void Launch(Vector2 velocity, Transform thrower)
    {
        owner = thrower;
        launchedAt = Time.time;
        rb.linearVelocity = velocity;

        if (owner != null)
            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(circle, c, true);
    }

    private void Update()
    {
        if (!activated && fuseTime > 0f && launchedAt > 0f && Time.time - launchedAt >= fuseTime)
            Activate();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (activated) return;
        if (GadgetUtility.IsEnemy(collision.collider)) return; // bounce off enemies, keep flying
        Activate();
    }

    /// <summary>Start emitting noise (called on landing or after the fuse).</summary>
    public void Activate()
    {
        if (activated) return;
        activated = true;
        expiresAt = Time.time + activeDuration;
        body.color = decoyColor;
        StartCoroutine(PulseLoop());
    }

    private IEnumerator PulseLoop()
    {
        while (Time.time < expiresAt)
        {
            EmitPulse();
            yield return new WaitForSeconds(pulseInterval);
        }
        Destroy(gameObject);
    }

    private void EmitPulse()
    {
        if (pulseSound != null) AudioSource.PlayClipAtPoint(pulseSound, transform.position, pulseVolume);
        StartCoroutine(RingWave());

        ContactFilter2D filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = listenerMask };
        hits.Clear();
        Physics2D.OverlapCircle(transform.position, noiseRadius, filter, hits);

        HashSet<IHearNoise> notified = new HashSet<IHearNoise>();
        foreach (Collider2D c in hits)
        {
            if (c == null || c == circle) continue;
            IHearNoise listener = c.GetComponentInParent<IHearNoise>();
            if (listener == null || !notified.Add(listener)) continue;
            listener.HearNoise(transform.position, expiresAt, this);
        }
    }

    /// <summary>Expanding cyan ring that fades out - the visible "sound wave".</summary>
    private IEnumerator RingWave()
    {
        const int segments = 40;
        GameObject ringObj = new GameObject("NoiseRing");
        ringObj.transform.position = transform.position;
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.loop = true;
        lr.useWorldSpace = true;
        lr.positionCount = segments;
        lr.widthMultiplier = 0.08f;
        lr.sortingOrder = 5;
        if (ringMaterial == null) ringMaterial = new Material(Shader.Find("Sprites/Default"));
        lr.material = ringMaterial;

        Vector3 center = transform.position;
        float t = 0f;
        while (t < ringDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / ringDuration);
            float r = Mathf.Lerp(0.2f, noiseRadius, k);
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                lr.SetPosition(i, center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            Color c = new Color(decoyColor.r, decoyColor.g, decoyColor.b, 1f - k);
            lr.startColor = c;
            lr.endColor = c;
            yield return null;
        }
        Destroy(ringObj);
    }

    private void OnDestroy()
    {
        if (ringMaterial != null) Destroy(ringMaterial);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.06f, 0.84f, 0.88f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}
