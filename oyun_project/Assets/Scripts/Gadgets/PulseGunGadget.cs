using UnityEngine;

/// <summary>
/// Invention 2 - Pulse Gun. Left Click fires a fast cyan pulse toward the cursor that stuns
/// AI enemies for 3 seconds (see <see cref="IStunnable"/> / <see cref="EnemyStunHandler"/>).
/// Swaps the held gun sprite to <see cref="rechargingHandSprite"/> during its 4s cooldown.
/// </summary>
public class PulseGunGadget : Gadget
{
    [Header("Pulse Gun")]
    [Tooltip("Prefab with PulseProjectile. If empty, one is generated at runtime.")]
    [SerializeField] private PulseProjectile projectilePrefab;
    [SerializeField, Min(0f)] private float stunDuration = 3f;
    [SerializeField, Min(1)] private int maxActiveBolts = 1;

    [Header("Visuals")]
    [Tooltip("Shown in GunPivot while on cooldown (gun_pulse_recharging).")]
    [SerializeField] private Sprite rechargingHandSprite;

    private PulseProjectile[] activeBolts = new PulseProjectile[0];

    public override Sprite CurrentHandSprite =>
        IsReady || rechargingHandSprite == null ? base.CurrentHandSprite : rechargingHandSprite;

    protected override bool Fire()
    {
        activeBolts = System.Array.FindAll(activeBolts, b => b != null);
        while (activeBolts.Length >= maxActiveBolts)
        {
            if (activeBolts[0] != null) Destroy(activeBolts[0].gameObject);
            activeBolts = activeBolts.Length > 1 ? activeBolts[1..] : new PulseProjectile[0];
        }

        PulseProjectile p = projectilePrefab != null
            ? Instantiate(projectilePrefab, MuzzlePosition, Quaternion.identity)
            : CreateRuntimeProjectile(MuzzlePosition);
        if (p == null) return false;

        p.StunDuration = stunDuration;
        p.Launch(AimDirection, Owner);

        System.Array.Resize(ref activeBolts, activeBolts.Length + 1);
        activeBolts[activeBolts.Length - 1] = p;
        return true;
    }

    private static PulseProjectile CreateRuntimeProjectile(Vector2 pos)
    {
        GameObject go = new GameObject("PulseProjectile (Runtime)");
        go.transform.position = pos;
        go.AddComponent<Rigidbody2D>();
        go.AddComponent<CircleCollider2D>();
        return go.AddComponent<PulseProjectile>();
    }
}
