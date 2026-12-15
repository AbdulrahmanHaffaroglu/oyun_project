using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Base class for all of Dr. Watt's gadgets. The <see cref="GadgetManager"/> feeds it the aim
/// direction every frame and forwards Left Click (primary) / Right Click (secondary).
/// </summary>
public abstract class Gadget : MonoBehaviour
{
    /// <summary>Player tech colour (#0FD6E0).</summary>
    public static readonly Color TechCyan = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    /// <summary>Player tech dark blue (#174F80).</summary>
    public static readonly Color TechBlue = new Color32(0x17, 0x4F, 0x80, 0xFF);

    [Header("Gadget Info")]
    [SerializeField] private string gadgetName = "Gadget";
    [SerializeField] private Sprite icon;
    [SerializeField] private Sprite handSprite;
    [SerializeField, Min(0f)] private float cooldown = 0.5f;
    [SerializeField, Min(0)] private int energyCost = 1;
    [Tooltip("How many shots can be fired before the full cooldown triggers (e.g. 2 for Standing Platform).")]
    [SerializeField, Min(1)] private int shotsBeforeCooldown = 1;
    [SerializeField, Min(0f)] private float burstShotDelay = 0.25f;

    [Header("Feedback (Optional)")]
    [SerializeField] private AudioClip fireSound;
    [SerializeField, Range(0f, 1f)] private float fireVolume = 0.8f;
    [SerializeField] private UnityEvent onFired;

    private float nextFireTime;
    private int shotsUsedInBurst;

    public string GadgetName => gadgetName;
    public virtual Sprite Icon => icon;
    public virtual Sprite CurrentHandSprite => handSprite;
    public bool IsReady => Time.time >= nextFireTime;
    public int EnergyCost => energyCost;

    /// <summary>Set by the manager: who owns this gadget, where it fires from, where it aims.</summary>
    public GadgetManager Manager { get; private set; }
    protected Transform Owner => Manager != null ? Manager.transform : transform;
    protected Vector2 MuzzlePosition => Manager != null ? Manager.MuzzlePosition : (Vector2)transform.position;
    protected Vector2 AimDirection => Manager != null ? Manager.AimDirection : Vector2.right;
    protected Vector2 AimPoint => Manager != null ? Manager.AimWorldPoint : (Vector2)transform.position + Vector2.right;

    public void Bind(GadgetManager manager) => Manager = manager;

    protected void ApplyDefaultsIfUnset(string defaultName, float defaultCooldown, int defaultEnergyCost)
    {
        if (gadgetName == "Gadget")
        {
            gadgetName = defaultName;
            cooldown = defaultCooldown;
            energyCost = defaultEnergyCost;
        }
    }

    /// <summary>Left Click. Default: check energy, fire if off cooldown, then apply burst or full cooldown.</summary>
    public virtual void Primary()
    {
        if (!IsReady) return;

        PlayerEnergy energy = Owner != null ? Owner.GetComponentInParent<PlayerEnergy>() : null;
        if (energy != null && energyCost > 0 && !energy.HasEnergy(energyCost))
        {
            energy.TrySpendEnergy(energyCost);
            return;
        }

        if (!Fire()) return;

        if (energy != null && energyCost > 0)
            energy.TrySpendEnergy(energyCost);

        shotsUsedInBurst++;
        if (shotsUsedInBurst >= Mathf.Max(1, shotsBeforeCooldown))
        {
            shotsUsedInBurst = 0;
            nextFireTime = Time.time + cooldown;
        }
        else
        {
            nextFireTime = Time.time + burstShotDelay;
        }

        if (fireSound != null) AudioSource.PlayClipAtPoint(fireSound, MuzzlePosition, fireVolume);
        onFired?.Invoke();
    }

    /// <summary>Right Click. Optional per gadget.</summary>
    public virtual void Secondary() { }

    public virtual void OnEquipped() { }
    public virtual void OnUnequipped() { }

    /// <summary>Perform the shot. Return false to cancel (no cooldown / feedback).</summary>
    protected abstract bool Fire();

    /// <summary>True if the collider belongs to the player who owns this gadget.</summary>
    protected bool IsOwner(Collider2D col) => col != null && Owner != null && col.transform.IsChildOf(Owner);

    /// <summary>Makes a projectile ignore every collider on the owner.</summary>
    protected void IgnoreOwnerCollisions(Collider2D projectileCollider)
    {
        if (projectileCollider == null || Owner == null) return;
        foreach (Collider2D c in Owner.GetComponentsInChildren<Collider2D>(true))
            Physics2D.IgnoreCollision(projectileCollider, c, true);
    }
}
