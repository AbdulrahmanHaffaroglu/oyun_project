using UnityEngine;

/// <summary>
/// Invention 3 - Decoy. Left Click throws a <see cref="DecoyDevice"/> on a ballistic arc that lands
/// on the cursor position (clamped to a max throw speed). Enforces a max number of active decoys.
/// </summary>
public class DecoyGadget : Gadget
{
    [Header("Decoy")]
    [Tooltip("Prefab with DecoyDevice. If empty, one is generated at runtime.")]
    [SerializeField] private DecoyDevice decoyPrefab;
    [SerializeField, Min(1)] private int maxActiveDecoys = 1;
    [SerializeField, Min(1f)] private float maxThrowSpeed = 14f;
    [Tooltip("Flight time per world unit of distance (bigger = higher, slower arcs).")]
    [SerializeField, Min(0.01f)] private float flightTimePerUnit = 0.08f;
    [SerializeField, Min(0.1f)] private float minFlightTime = 0.35f;

    private DecoyDevice[] active = new DecoyDevice[0];

    protected override bool Fire()
    {
        PruneAndLimit();

        DecoyDevice d = decoyPrefab != null
            ? Instantiate(decoyPrefab, MuzzlePosition, Quaternion.identity)
            : CreateRuntimeDecoy(MuzzlePosition);
        if (d == null) return false;

        d.Launch(ComputeArcVelocity(MuzzlePosition, AimPoint, d.GravityScale), Owner);

        System.Array.Resize(ref active, active.Length + 1);
        active[active.Length - 1] = d;
        return true;
    }

    /// <summary>Velocity that makes a projectile under gravity reach target in time t (clamped).</summary>
    private Vector2 ComputeArcVelocity(Vector2 from, Vector2 to, float gravityScale)
    {
        Vector2 delta = to - from;
        float t = Mathf.Max(minFlightTime, delta.magnitude * flightTimePerUnit + minFlightTime);
        Vector2 g = Physics2D.gravity * gravityScale;
        Vector2 v = (delta - 0.5f * g * t * t) / t;
        return Vector2.ClampMagnitude(v, maxThrowSpeed);
    }

    private void PruneAndLimit()
    {
        active = System.Array.FindAll(active, x => x != null);
        while (active.Length >= maxActiveDecoys)
        {
            if (active[0] != null) Destroy(active[0].gameObject);
            active = active.Length > 1 ? active[1..] : new DecoyDevice[0];
        }
    }

    private static DecoyDevice CreateRuntimeDecoy(Vector2 pos)
    {
        GameObject go = new GameObject("DecoyDevice (Runtime)");
        go.transform.position = pos;
        go.AddComponent<Rigidbody2D>();
        go.AddComponent<CircleCollider2D>();
        return go.AddComponent<DecoyDevice>();
    }
}
