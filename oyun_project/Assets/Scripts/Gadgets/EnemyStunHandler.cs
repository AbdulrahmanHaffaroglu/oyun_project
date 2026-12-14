using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Drop-in <see cref="IStunnable"/> for any enemy (drone, ground robot, turret).
/// While stunned it disables the listed AI behaviours (patrol / aim / fire / detection scripts),
/// freezes the Rigidbody2D, and flickers the sprites between cyan sparks and a dimmed sensor colour.
/// After the duration it "reboots": re-enables the behaviours and restores colours.
/// Enemy scripts can also simply check <see cref="IsStunned"/> each frame instead.
/// </summary>
[DisallowMultipleComponent]
public class EnemyStunHandler : MonoBehaviour, IStunnable
{
    [Header("Disabled While Stunned")]
    [Tooltip("AI scripts to switch off (patrol, aiming, shooting, vision). Leave empty to auto-collect every other MonoBehaviour on this object.")]
    [SerializeField] private MonoBehaviour[] aiBehaviours;
    [SerializeField] private bool freezeRigidbody = true;
    [Tooltip("Optional child objects to hide while stunned (vision cone, laser sight, alert icon).")]
    [SerializeField] private GameObject[] hideWhileStunned;

    [Header("Visual Cue")]
    [SerializeField] private SpriteRenderer[] renderers;
    [SerializeField] private Color sparkColor = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    [SerializeField] private Color dimmedColor = new Color32(0x34, 0x10, 0x1A, 0xFF);
    [SerializeField, Min(0.02f)] private float flickerInterval = 0.08f;
    [Tooltip("Animated stun_effect frames shown over the stunned enemy.")]
    [SerializeField] private Sprite[] stunEffectFrames;
    [SerializeField, Min(1f)] private float stunEffectFps = 10f;
    [SerializeField] private Vector2 stunEffectOffset = new Vector2(0f, 0.8f);

    [Header("Events (Optional)")]
    [SerializeField] private UnityEvent onStunned;
    [SerializeField] private UnityEvent onRebooted;

    private Rigidbody2D rb;
    private Color[] originalColors;
    private bool[] behaviourWasEnabled;
    private RigidbodyType2D originalBodyType;
    private SpriteRenderer stunEffectRenderer;
    private float stunnedUntil;
    private Coroutine routine;

    public bool IsStunned => Time.time < stunnedUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (aiBehaviours == null || aiBehaviours.Length == 0)
        {
            var list = new System.Collections.Generic.List<MonoBehaviour>();
            foreach (MonoBehaviour mb in GetComponents<MonoBehaviour>())
                if (mb != this) list.Add(mb);
            aiBehaviours = list.ToArray();
        }

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void Stun(float duration, Vector2 source)
    {
        if (duration <= 0f) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        if (routine == null) routine = StartCoroutine(StunRoutine());
    }

    /// <summary>Compatibility with the project's DisableTemporarily convention.</summary>
    public void DisableTemporarily(float duration) => Stun(duration, transform.position);

    private IEnumerator StunRoutine()
    {
        EnterStun();
        onStunned?.Invoke();

        bool spark = true;
        while (IsStunned)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = spark ? sparkColor : dimmedColor;
            spark = !spark;
            yield return new WaitForSeconds(flickerInterval);
        }

        ExitStun();
        routine = null;
        onRebooted?.Invoke();
    }

    private void EnterStun()
    {
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) originalColors[i] = renderers[i].color;

        behaviourWasEnabled = new bool[aiBehaviours.Length];
        for (int i = 0; i < aiBehaviours.Length; i++)
        {
            if (aiBehaviours[i] == null) continue;
            behaviourWasEnabled[i] = aiBehaviours[i].enabled;
            aiBehaviours[i].enabled = false;
        }

        if (hideWhileStunned != null)
            foreach (GameObject go in hideWhileStunned) if (go != null) go.SetActive(false);

        EnsureStunEffectRenderer();
        if (stunEffectRenderer != null) stunEffectRenderer.enabled = true;

        if (freezeRigidbody && rb != null)
        {
            originalBodyType = rb.bodyType;
            rb.linearVelocity = new Vector2(0f, rb.bodyType == RigidbodyType2D.Dynamic ? rb.linearVelocity.y : 0f);
            if (rb.bodyType == RigidbodyType2D.Kinematic) rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            // Ground robots keep gravity (Dynamic) but lose horizontal drive; flying drones (Kinematic) just hang.
        }
    }

    private void ExitStun()
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null && originalColors != null && i < originalColors.Length)
                renderers[i].color = originalColors[i];

        for (int i = 0; i < aiBehaviours.Length; i++)
            if (aiBehaviours[i] != null && behaviourWasEnabled != null && behaviourWasEnabled[i])
                aiBehaviours[i].enabled = true;

        if (hideWhileStunned != null)
            foreach (GameObject go in hideWhileStunned) if (go != null) go.SetActive(true);

        if (stunEffectRenderer != null) stunEffectRenderer.enabled = false;

        if (freezeRigidbody && rb != null) rb.bodyType = originalBodyType;
    }

    private void Update()
    {
        if (IsStunned && stunEffectRenderer != null && stunEffectFrames != null && stunEffectFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * stunEffectFps) % stunEffectFrames.Length;
            stunEffectRenderer.sprite = stunEffectFrames[idx];
        }
    }

    private void EnsureStunEffectRenderer()
    {
        if (stunEffectRenderer != null || stunEffectFrames == null || stunEffectFrames.Length == 0) return;
        Transform existing = transform.Find("StunEffect");
        GameObject obj = existing != null ? existing.gameObject : new GameObject("StunEffect");
        if (existing == null) obj.transform.SetParent(transform, false);
        obj.transform.localPosition = stunEffectOffset;
        stunEffectRenderer = obj.GetComponent<SpriteRenderer>();
        if (stunEffectRenderer == null) stunEffectRenderer = obj.AddComponent<SpriteRenderer>();
        stunEffectRenderer.sprite = stunEffectFrames[0];
        GadgetUtility.ApplyForegroundSorting(stunEffectRenderer, 8);
        stunEffectRenderer.enabled = false;
    }

    private void FixedUpdate()
    {
        // Keep stunned dynamic bodies from sliding (AI is off, but momentum could carry them).
        if (IsStunned && freezeRigidbody && rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void OnDisable()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; ExitStun(); }
        stunnedUntil = 0f;
    }
}
