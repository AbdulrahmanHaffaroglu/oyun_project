using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 360-degree protective shield represented by 3 small orbiting shield icons turning horizontally along
/// the X-axis around the middle point of Dr. Watt. Blocks up to 3 enemy hits/bullets from all directions
/// (does NOT block level obstacles like spikes, lasers, electric floors, or crushers). Each absorbed hit
/// removes one orbiting shield until broken.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class PlayerShield : MonoBehaviour
{
    private static readonly Dictionary<Transform, PlayerShield> activeShields = new Dictionary<Transform, PlayerShield>();

    [Header("Protection")]
    [SerializeField, Min(1)] private int maxHits = 3;
    [Tooltip("Seconds before the shield automatically expires. 0 = lasts until all 3 hits are absorbed.")]
    [SerializeField, Min(0f)] private float duration = 0f;
    [Tooltip("Brief invulnerability window after an enemy contact hit so it only consumes 1 shield.")]
    [SerializeField, Min(0f)] private float hitCooldown = 0.45f;
    [SerializeField, Min(0.3f)] private float shieldRadius = 1.35f;

    [Header("Orbiting Shield Visuals")]
    [Tooltip("Optional custom sprite for each small shield. Leave empty to use the built-in pixel-art mini shield.")]
    [SerializeField] private Sprite shieldIconSprite;
    [SerializeField, Min(0.1f)] private float shieldIconScale = 0.65f;
    [Tooltip("Orbit speed around the player in degrees per second.")]
    [SerializeField] private float orbitSpeed = 160f;
    [SerializeField] private float orbitYOffset = 0f;
    [Tooltip("Subtle vertical tilt of the horizontal ring (0 = strictly flat along the X-axis).")]
    [SerializeField, Min(0f)] private float orbitVerticalTilt = 0.12f;
    [SerializeField] private int frontSortingOrder = 9;
    [SerializeField] private int backSortingOrder = -1;
    [SerializeField, Min(0f)] private float blinkWarning = 1f;

    [Header("Audio & Events (Optional)")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip breakSound;
    [SerializeField, Range(0f, 1f)] private float audioVolume = 0.8f;
    [SerializeField] private UnityEvent onHitAbsorbed;
    [SerializeField] private UnityEvent onShieldBroken;

    private CircleCollider2D circle;
    private SpriteRenderer[] shieldIcons;
    private Transform owner;
    private Collider2D ownerCollider;
    private SpriteRenderer ownerRenderer;
    private int remainingHits;
    private float activatedAt;
    private float invulnerableUntil;
    private float flashUntil;
    private float orbitAngle;
    private bool isBroken;

    public event Action<PlayerShield> Broken;
    public int RemainingHits => remainingHits;
    public int MaxHits => maxHits;

    /// <summary>
    /// Called by AI enemies before killing the player on contact. Returns true if an active shield absorbed the hit.
    /// </summary>
    public static bool TryAbsorbHit(Collider2D playerCollider, Vector2 threatPos)
    {
        if (playerCollider == null) return false;
        PlayerMovement pm = playerCollider.GetComponentInParent<PlayerMovement>();
        Transform root = pm != null ? pm.transform : playerCollider.transform;

        if (!activeShields.TryGetValue(root, out PlayerShield shield) || shield == null || shield.isBroken)
            return false;

        shield.AbsorbHit(threatPos, true);
        return true;
    }

    /// <summary>
    /// Activates a temporary 360-degree orbiting shield around the carrier for <paramref name="durationSeconds"/>.
    /// Leaves any active permanent gadget shield intact; refreshes an existing temporary shield.
    /// </summary>
    public static PlayerShield ActivateTemporary(Transform carrier, float durationSeconds)
    {
        if (carrier == null || durationSeconds <= 0f) return null;

        PlayerMovement pm = carrier.GetComponentInParent<PlayerMovement>();
        Transform root = pm != null ? pm.transform : carrier;

        if (activeShields.TryGetValue(root, out PlayerShield existing) && existing != null && !existing.isBroken)
        {
            if (existing.duration > 0f)
            {
                existing.remainingHits = existing.maxHits;
                existing.activatedAt = Time.time;
                existing.duration = Mathf.Max(existing.duration, durationSeconds);
                existing.UpdateOrbitingShields(true);
            }
            return existing;
        }

        GameObject go = new GameObject("PlayerShield (Checkpoint)");
        go.transform.position = root.position;
        go.AddComponent<CircleCollider2D>();
        PlayerShield shield = go.AddComponent<PlayerShield>();
        shield.duration = durationSeconds;
        shield.Bind(root);
        return shield;
    }

    private void Awake()
    {
        circle = GetComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = shieldRadius;
        transform.localScale = Vector3.one;

        EnsureVisuals();
    }

    public void Bind(Transform carrier)
    {
        owner = carrier;
        remainingHits = maxHits;
        activatedAt = Time.time;
        invulnerableUntil = 0f;
        flashUntil = 0f;
        orbitAngle = 0f;
        isBroken = false;

        if (owner != null)
        {
            if (activeShields.TryGetValue(owner, out PlayerShield existing) && existing != null && existing != this)
                existing.BreakShield();

            activeShields[owner] = this;
            ownerCollider = owner.GetComponent<Collider2D>();
            ownerRenderer = owner.GetComponent<SpriteRenderer>();
            transform.position = GetOwnerCenter();

            foreach (Collider2D c in owner.GetComponentsInChildren<Collider2D>(true))
                Physics2D.IgnoreCollision(circle, c, true);
        }

        UpdateOrbitingShields(true);
    }

    public void AbsorbHit(Vector2 threatPos, bool respectCooldown = true)
    {
        if (isBroken) return;
        if (respectCooldown && Time.time < invulnerableUntil) return;

        remainingHits--;
        invulnerableUntil = Time.time + hitCooldown;
        flashUntil = Time.time + 0.14f;

        SettingsUI.PlaySFX(hitSound, audioVolume);

        onHitAbsorbed?.Invoke();

        if (remainingHits <= 0)
            BreakShield();
    }

    public void BreakShield()
    {
        if (isBroken) return;
        isBroken = true;

        if (owner != null && activeShields.TryGetValue(owner, out PlayerShield registered) && registered == this)
            activeShields.Remove(owner);

        SettingsUI.PlaySFX(breakSound, audioVolume);

        onShieldBroken?.Invoke();
        Broken?.Invoke(this);
        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        if (isBroken) return;
        if (owner == null)
        {
            BreakShield();
            return;
        }
        transform.position = GetOwnerCenter();
    }

    private Vector3 GetOwnerCenter()
    {
        if (ownerCollider != null) return ownerCollider.bounds.center;
        if (ownerRenderer != null) return ownerRenderer.bounds.center;
        return owner != null ? owner.position : transform.position;
    }

    private void Update()
    {
        if (isBroken) return;

        orbitAngle = (orbitAngle + orbitSpeed * Time.deltaTime) % 360f;

        bool visible = true;
        if (duration > 0f)
        {
            float remaining = duration - (Time.time - activatedAt);
            if (remaining <= 0f)
            {
                BreakShield();
                return;
            }
            if (remaining <= blinkWarning)
                visible = Mathf.FloorToInt(remaining * 10f) % 2 == 0;
        }

        UpdateOrbitingShields(visible);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isBroken || other == null) return;
        if (owner != null && other.transform.IsChildOf(owner)) return;
        if (GadgetUtility.IsPlayer(other)) return;
        if (other.GetComponentInParent<StandingPlatformProjectile>() != null) return;
        if (other.GetComponentInParent<PulseProjectile>() != null) return;
        if (other.GetComponentInParent<DecoyDevice>() != null) return;
        if (other.GetComponentInParent<PlayerShield>() != null) return;

        // Intercept incoming enemy projectiles (e.g. turret bullets) from any 360-degree angle.
        Rigidbody2D otherRb = other.attachedRigidbody;
        bool isEnemyProjectile = otherRb != null
            && otherRb.bodyType != RigidbodyType2D.Static
            && other.GetComponentInParent<IStunnable>() == null
            && other.GetComponentInParent<EnemyStunHandler>() == null
            && (other.CompareTag("Enemy") || other.name.IndexOf("Bullet", StringComparison.OrdinalIgnoreCase) >= 0 || other.name.IndexOf("Projectile", StringComparison.OrdinalIgnoreCase) >= 0);

        if (isEnemyProjectile)
        {
            AbsorbHit(other.ClosestPoint(transform.position), false);
            Destroy(otherRb.gameObject);
        }
    }

    private void EnsureVisuals()
    {
        Sprite spriteToUse = shieldIconSprite != null ? shieldIconSprite : GadgetUtility.MiniShield;
        shieldIcons = new SpriteRenderer[maxHits];

        for (int i = 0; i < maxHits; i++)
        {
            string iconName = $"ShieldIcon_{i}";
            Transform existing = transform.Find(iconName);
            GameObject iconObj = existing != null ? existing.gameObject : new GameObject(iconName);
            if (existing == null) iconObj.transform.SetParent(transform, false);

            iconObj.transform.localScale = Vector3.one * shieldIconScale;
            SpriteRenderer sr = iconObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = iconObj.AddComponent<SpriteRenderer>();
            sr.sprite = spriteToUse;
            sr.drawMode = SpriteDrawMode.Simple;
            GadgetUtility.ApplyForegroundSorting(sr, frontSortingOrder);

            shieldIcons[i] = sr;
        }
    }

    private void UpdateOrbitingShields(bool visible)
    {
        if (shieldIcons == null || shieldIcons.Length == 0) return;

        int activeCount = Mathf.Clamp(remainingHits, 0, shieldIcons.Length);
        bool isFlashing = Time.time < flashUntil;
        Color flashTint = new Color(1f, 0.9f, 0.7f, 1f);

        for (int i = 0; i < shieldIcons.Length; i++)
        {
            SpriteRenderer sr = shieldIcons[i];
            if (sr == null) continue;

            bool isActive = i < activeCount;
            if (sr.gameObject.activeSelf != isActive)
                sr.gameObject.SetActive(isActive);

            if (!isActive) continue;

            float angleDeg = orbitAngle + i * (360f / activeCount);
            float rad = angleDeg * Mathf.Deg2Rad;
            float x = Mathf.Cos(rad) * shieldRadius;
            float depth = Mathf.Sin(rad); // -1 = closest/front, +1 = farthest/back
            float y = orbitYOffset + depth * orbitVerticalTilt;

            sr.transform.localPosition = new Vector3(x, y, 0f);
            sr.transform.localRotation = Quaternion.identity;

            float depthScale = Mathf.Lerp(1.1f, 0.78f, (depth + 1f) * 0.5f);
            sr.transform.localScale = Vector3.one * (shieldIconScale * depthScale);
            sr.sortingOrder = depth < 0f ? frontSortingOrder : backSortingOrder;
            sr.enabled = visible;
            sr.color = isFlashing
                ? flashTint
                : (depth < 0f ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f));
        }
    }

    private void OnDisable()
    {
        if (owner != null && activeShields.TryGetValue(owner, out PlayerShield registered) && registered == this)
            activeShields.Remove(owner);
    }

    private void OnDestroy()
    {
        if (owner != null && activeShields.TryGetValue(owner, out PlayerShield registered) && registered == this)
            activeShields.Remove(owner);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Gadget.TechCyan;
        Gizmos.DrawWireSphere(transform.position, shieldRadius);
    }
}
