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
    [SerializeField, Min(0.5f)] private float noiseRadius = 6f;
    [SerializeField, Min(0.1f)] private float pulseInterval = 0.8f;
    [Tooltip("Seconds the decoy keeps making noise once activated.")]
    [SerializeField, Min(0.5f)] private float activeDuration = 4f;
    [Tooltip("Activates after this many seconds even if it never lands.")]
    [SerializeField, Min(0f)] private float fuseTime = 1.2f;
    [SerializeField] private LayerMask listenerMask = ~0;

    [Header("Physics")]
    [SerializeField, Min(0.05f)] private float radius = 0.22f;
    [SerializeField, Min(0f)] private float gravityScale = 2f;

    [Header("Sprites (Weapons Pack)")]
    [SerializeField] private Sprite[] thrownFrames;
    [SerializeField, Min(1f)] private float thrownFps = 12f;
    [SerializeField] private Sprite[] activeFrames;
    [SerializeField, Min(1f)] private float activeFps = 6f;
    [SerializeField] private Sprite[] soundwaveFrames;
    [SerializeField, Min(1f)] private float soundwaveFps = 8f;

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
    private bool planted;
    private float activatedAt;
    private float expiresAt;
    private float launchedAt;
    private SpriteRenderer soundwaveRenderer;
    private Coroutine soundwaveRoutine;
    private readonly List<Collider2D> hits = new List<Collider2D>(16);
    private Material ringMaterial;

    private bool HasRealSprites =>
        (thrownFrames != null && thrownFrames.Length > 0) ||
        (activeFrames != null && activeFrames.Length > 0);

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
        GadgetUtility.ApplyForegroundSorting(body, 6);

        if (HasRealSprites)
        {
            body.color = Color.white;
            transform.localScale = Vector3.one;
            if (thrownFrames != null && thrownFrames.Length > 0) body.sprite = thrownFrames[0];
        }
        else
        {
            if (body.sprite == null) body.sprite = GadgetUtility.Circle;
            body.color = idleColor;
            if (body.sprite == GadgetUtility.Circle) transform.localScale = Vector3.one * (radius * 2f);
        }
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
        if (!activated)
        {
            if (body != null && thrownFrames != null && thrownFrames.Length > 0)
            {
                int idx = Mathf.FloorToInt((Time.time - launchedAt) * thrownFps) % thrownFrames.Length;
                body.sprite = thrownFrames[idx];
            }

            if (fuseTime > 0f && launchedAt > 0f && Time.time - launchedAt >= fuseTime)
                Activate();
            return;
        }

        if (body != null && activeFrames != null && activeFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt((Time.time - activatedAt) * activeFps) % activeFrames.Length;
            body.sprite = activeFrames[idx];
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (GadgetUtility.IsEnemy(collision.collider)) return; // bounce off enemies, keep flying

        if (!planted && HasGroundContact(collision))
            PlantInGround();

        if (!activated)
            Activate();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (planted || GadgetUtility.IsEnemy(collision.collider)) return;

        if (HasGroundContact(collision))
            PlantInGround();
    }

    private static bool HasGroundContact(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
                return true;
        }
        return false;
    }

    private void PlantInGround()
    {
        planted = true;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        circle.isTrigger = true;
    }

    /// <summary>Start emitting noise (called on landing or after the fuse).</summary>
    public void Activate()
    {
        if (activated) return;
        activated = true;
        activatedAt = Time.time;
        expiresAt = activatedAt + activeDuration;
        if (body != null) body.color = HasRealSprites ? Color.white : decoyColor;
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

        if (soundwaveFrames != null && soundwaveFrames.Length > 0)
        {
            if (soundwaveRoutine != null) StopCoroutine(soundwaveRoutine);
            soundwaveRoutine = StartCoroutine(PlaySoundwaveSprite());
        }
        else
        {
            StartCoroutine(RingWave());
        }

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

    private IEnumerator PlaySoundwaveSprite()
    {
        if (soundwaveRenderer == null)
        {
            Transform existing = transform.Find("Soundwave");
            GameObject swObj = existing != null ? existing.gameObject : new GameObject("Soundwave");
            if (existing == null) swObj.transform.SetParent(transform, false);
            swObj.transform.localPosition = Vector3.zero;
            soundwaveRenderer = swObj.GetComponent<SpriteRenderer>();
            if (soundwaveRenderer == null) soundwaveRenderer = swObj.AddComponent<SpriteRenderer>();
            GadgetUtility.ApplyForegroundSorting(soundwaveRenderer, 7);
        }

        soundwaveRenderer.enabled = true;
        float frameTime = 1f / Mathf.Max(1f, soundwaveFps);
        for (int i = 0; i < soundwaveFrames.Length; i++)
        {
            soundwaveRenderer.sprite = soundwaveFrames[i];
            yield return new WaitForSeconds(frameTime);
        }
        soundwaveRenderer.enabled = false;
        soundwaveRoutine = null;
    }

    /// <summary>Fallback expanding cyan ring when no soundwave sprite frames are assigned.</summary>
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
        GadgetUtility.ApplyForegroundSorting(lr, 5);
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
