using UnityEngine;

/// <summary>
/// Invention 2 - Pulse Gun. Left Click fires a fast cyan pulse toward the cursor that stuns
/// AI enemies for 3 seconds (see <see cref="IStunnable"/> / <see cref="EnemyStunHandler"/>).
/// </summary>
public class PulseGunGadget : Gadget
{
    [Header("Pulse Gun")]
    [Tooltip("Prefab with PulseProjectile. If empty, one is generated at runtime.")]
    [SerializeField] private PulseProjectile projectilePrefab;
    [SerializeField, Min(0f)] private float stunDuration = 3f;

    protected override bool Fire()
    {
        PulseProjectile p = projectilePrefab != null
            ? Instantiate(projectilePrefab, MuzzlePosition, Quaternion.identity)
            : CreateRuntimeProjectile(MuzzlePosition);
        if (p == null) return false;

        p.StunDuration = stunDuration;
        p.Launch(AimDirection, Owner);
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
