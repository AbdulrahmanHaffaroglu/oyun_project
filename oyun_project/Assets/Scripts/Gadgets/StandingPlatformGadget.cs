using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Invention 1 - Standing Platform.
/// Left Click: fire a cyan bolt toward the cursor. Left Click again (or Right Click) while it flies:
/// freeze it into a solid platform. Firing again replaces the oldest platform beyond the max limit.
/// </summary>
public class StandingPlatformGadget : Gadget
{
    [Header("Standing Platform")]
    [Tooltip("Prefab with StandingPlatformProjectile. If empty, one is generated at runtime.")]
    [SerializeField] private StandingPlatformProjectile projectilePrefab;
    [SerializeField, Min(1)] private int maxActivePlatforms = 2;

    private readonly List<StandingPlatformProjectile> active = new List<StandingPlatformProjectile>();
    private StandingPlatformProjectile inFlight;

    public override void Primary()
    {
        // Second click while the bolt is travelling = deploy it (no cooldown cost).
        if (inFlight != null && inFlight.IsFlying)
        {
            DeployInFlight();
            return;
        }
        base.Primary();
    }

    public override void Secondary() => DeployInFlight();

    public override void OnUnequipped() => DeployInFlight();

    protected override bool Fire()
    {
        active.RemoveAll(p => p == null);
        while (active.Count >= maxActivePlatforms)
        {
            StandingPlatformProjectile oldest = active[0];
            active.RemoveAt(0);
            if (oldest != null) oldest.Remove();
        }

        StandingPlatformProjectile p = projectilePrefab != null
            ? Instantiate(projectilePrefab, MuzzlePosition, Quaternion.identity)
            : CreateRuntimeProjectile(MuzzlePosition);
        if (p == null) return false;

        p.Removed += OnRemoved;
        p.Launch(AimDirection, Owner);
        active.Add(p);
        inFlight = p;
        return true;
    }

    private void DeployInFlight()
    {
        if (inFlight != null && inFlight.IsFlying) inFlight.Deploy();
        inFlight = null;
    }

    private void OnRemoved(StandingPlatformProjectile p)
    {
        active.Remove(p);
        if (inFlight == p) inFlight = null;
    }

    private static StandingPlatformProjectile CreateRuntimeProjectile(Vector2 pos)
    {
        GameObject go = new GameObject("StandingPlatformProjectile (Runtime)");
        go.transform.position = pos;
        go.AddComponent<Rigidbody2D>();
        go.AddComponent<BoxCollider2D>();
        return go.AddComponent<StandingPlatformProjectile>();
    }

    private void OnDestroy()
    {
        foreach (StandingPlatformProjectile p in active)
            if (p != null) p.Removed -= OnRemoved;
    }
}
