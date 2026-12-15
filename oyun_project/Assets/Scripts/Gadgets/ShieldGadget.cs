using UnityEngine;

/// <summary>
/// Invention 4 - 360-degree Protective Shield.
/// Left Click activates 3 small orbiting shields around Dr. Watt that block up to 3 enemy hits/bullets
/// from all directions (uses PlayerEnergy = 3, cooldown = 1s). Prevents re-casting while active so energy
/// is never wasted.
/// </summary>
public class ShieldGadget : Gadget
{
    [Header("Energy Shield")]
    [Tooltip("Prefab with PlayerShield. If empty, a 3-hit orbiting runtime shield is created automatically.")]
    [SerializeField] private PlayerShield shieldPrefab;
    [SerializeField] private bool blockRefireWhileActive = true;

    private PlayerShield activeShield;

    public override Sprite Icon => base.Icon != null ? base.Icon : GadgetUtility.MiniShield;

    private void Reset() => ApplyDefaultsIfUnset("Energy Shield", 1f, 3);
    private void Awake() => ApplyDefaultsIfUnset("Energy Shield", 1f, 3);

    protected override bool Fire()
    {
        if (blockRefireWhileActive && activeShield != null)
            return false;

        Vector2 spawnPos = Owner != null ? (Vector2)Owner.position : (Vector2)transform.position;
        PlayerShield shield = shieldPrefab != null
            ? Instantiate(shieldPrefab, spawnPos, Quaternion.identity)
            : CreateRuntimeShield(spawnPos);
        if (shield == null) return false;

        shield.Broken += OnShieldBroken;
        shield.Bind(Owner);
        activeShield = shield;
        return true;
    }

    private void OnShieldBroken(PlayerShield shield)
    {
        if (activeShield == shield)
            activeShield = null;
    }

    private static PlayerShield CreateRuntimeShield(Vector2 pos)
    {
        GameObject go = new GameObject("PlayerShield (Runtime)");
        go.transform.position = pos;
        go.AddComponent<CircleCollider2D>();
        return go.AddComponent<PlayerShield>();
    }

    private void OnDestroy()
    {
        if (activeShield != null)
            activeShield.Broken -= OnShieldBroken;
    }
}
