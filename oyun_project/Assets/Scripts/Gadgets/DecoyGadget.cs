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

    [Header("Trajectory Preview")]
    [SerializeField] private bool showTrajectory = true;
    [SerializeField] private bool hideCursorWhileAiming = true;
    [SerializeField, Min(0.05f)] private float dashLength = 0.22f;
    [SerializeField, Min(0.01f)] private float dashThickness = 0.06f;
    [SerializeField, Min(0.1f)] private float dashSpacing = 0.42f;
    [SerializeField, Range(4, 64)] private int maxDashes = 32;
    [SerializeField, Min(0.2f)] private float maxPreviewTime = 2.5f;
    [SerializeField, Min(0.01f)] private float simulationStep = 0.03f;
    [SerializeField, Min(0f)] private float dashScrollSpeed = 1.0f;
    [SerializeField] private Color trajectoryColor = new Color(0.06f, 0.84f, 0.88f, 0.92f);
    [SerializeField] private Color trajectoryEndColor = new Color(0.06f, 0.84f, 0.88f, 0.22f);
    [SerializeField] private bool showLandingMarker = true;
    [SerializeField, Min(0.05f)] private float landingMarkerSize = 0.18f;
    [SerializeField] private int sortingOrder = 12;

    private DecoyDevice[] active = new DecoyDevice[0];
    private bool isEquipped;
    private bool cursorHiddenByDecoy;
    private GameObject trajectoryRoot;
    private SpriteRenderer[] dashPool;
    private SpriteRenderer landingMarker;
    private readonly Vector2[] arcPoints = new Vector2[128];
    private readonly float[] arcLengths = new float[128];
    private readonly RaycastHit2D[] castHits = new RaycastHit2D[8];
    private ContactFilter2D solidFilter;

    private void Awake()
    {
        solidFilter = new ContactFilter2D { useTriggers = false };
    }

    public override void OnEquipped()
    {
        isEquipped = true;
    }

    public override void OnUnequipped()
    {
        isEquipped = false;
        HideTrajectory();
        RestoreCursor();
    }

    private void OnDisable()
    {
        HideTrajectory();
        RestoreCursor();
    }

    private void OnDestroy()
    {
        RestoreCursor();
        if (trajectoryRoot != null)
            Destroy(trajectoryRoot);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            RestoreCursor();
    }

    private void LateUpdate()
    {
        bool shouldShow = showTrajectory && isEquipped && Manager != null && Manager.Current == this && !PauseAndRestartUI.IsMenuOpen && !SettingsUI.IsOpen;
        if (!shouldShow)
        {
            HideTrajectory();
            RestoreCursor();
            return;
        }

        if (Application.isFocused)
            HideCursor();
        else
            RestoreCursor();

        UpdateTrajectory();
    }

    private void HideCursor()
    {
        if (!hideCursorWhileAiming) return;
        Cursor.visible = false;
        cursorHiddenByDecoy = true;
    }

    private void RestoreCursor()
    {
        if (!cursorHiddenByDecoy) return;
        Cursor.visible = true;
        cursorHiddenByDecoy = false;
    }

    private void EnsureTrajectoryPool()
    {
        if (trajectoryRoot == null)
        {
            trajectoryRoot = new GameObject("DecoyTrajectoryPreview");
            trajectoryRoot.transform.SetParent(null, false);
            trajectoryRoot.transform.localScale = Vector3.one;
        }

        if (dashPool == null || dashPool.Length != maxDashes)
        {
            if (dashPool != null)
            {
                for (int i = 0; i < dashPool.Length; i++)
                {
                    if (dashPool[i] != null)
                        Destroy(dashPool[i].gameObject);
                }
            }

            dashPool = new SpriteRenderer[maxDashes];
            for (int i = 0; i < maxDashes; i++)
            {
                GameObject dashGo = new GameObject($"Dash_{i}");
                dashGo.transform.SetParent(trajectoryRoot.transform, false);
                SpriteRenderer sr = dashGo.AddComponent<SpriteRenderer>();
                sr.sprite = GadgetUtility.Square;
                GadgetUtility.ApplyForegroundSorting(sr, sortingOrder);
                sr.enabled = false;
                dashPool[i] = sr;
            }
        }

        if (landingMarker == null)
        {
            GameObject markerGo = new GameObject("LandingMarker");
            markerGo.transform.SetParent(trajectoryRoot.transform, false);
            landingMarker = markerGo.AddComponent<SpriteRenderer>();
            landingMarker.sprite = GadgetUtility.Circle;
            GadgetUtility.ApplyForegroundSorting(landingMarker, sortingOrder + 1);
            landingMarker.enabled = false;
        }
    }

    private void HideTrajectory()
    {
        if (dashPool != null)
        {
            for (int i = 0; i < dashPool.Length; i++)
            {
                if (dashPool[i] != null)
                    dashPool[i].enabled = false;
            }
        }

        if (landingMarker != null)
            landingMarker.enabled = false;
    }

    private void UpdateTrajectory()
    {
        EnsureTrajectoryPool();

        Vector2 start = MuzzlePosition;
        float gravScale = decoyPrefab != null ? decoyPrefab.GravityScale : 2f;
        float castRadius = decoyPrefab != null ? decoyPrefab.Radius : 0.22f;
        Vector2 v0 = ComputeArcVelocity(start, AimPoint, gravScale);
        Vector2 g = Physics2D.gravity * gravScale;

        arcPoints[0] = start;
        arcLengths[0] = 0f;
        int count = 1;
        bool hitSomething = false;
        Vector2 hitPoint = start;

        float dt = Mathf.Max(0.01f, simulationStep);
        for (float t = dt; t <= maxPreviewTime && count < arcPoints.Length; t += dt)
        {
            Vector2 next = start + v0 * t + 0.5f * g * t * t;
            Vector2 prev = arcPoints[count - 1];
            Vector2 seg = next - prev;
            float segLen = seg.magnitude;

            if (segLen > 0.0001f)
            {
                Vector2 dir = seg / segLen;
                int hitCount = Physics2D.CircleCast(prev, castRadius, dir, solidFilter, castHits, segLen);

                float bestDist = float.MaxValue;
                Vector2 bestHitPoint = Vector2.zero;
                bool foundHit = false;

                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D col = castHits[i].collider;
                    if (col == null || IsOwner(col) || col.GetComponentInParent<DecoyDevice>() != null)
                        continue;

                    if (castHits[i].distance < bestDist)
                    {
                        bestDist = castHits[i].distance;
                        bestHitPoint = castHits[i].point;
                        foundHit = true;
                    }
                }

                if (foundHit)
                {
                    Vector2 impactPos = prev + dir * bestDist;
                    arcPoints[count] = impactPos;
                    arcLengths[count] = arcLengths[count - 1] + bestDist;
                    count++;
                    hitSomething = true;
                    hitPoint = bestHitPoint;
                    break;
                }
            }

            arcPoints[count] = next;
            arcLengths[count] = arcLengths[count - 1] + segLen;
            count++;
        }

        float readyAlpha = IsReady ? 1f : 0.38f;
        if (readyAlpha > 0.38f && EnergyCost > 0)
        {
            PlayerEnergy energy = Owner != null ? Owner.GetComponentInParent<PlayerEnergy>() : null;
            if (energy != null && !energy.HasEnergy(EnergyCost))
                readyAlpha = 0.38f;
        }

        float totalLen = arcLengths[count - 1];
        float spacing = Mathf.Max(0.1f, dashSpacing);
        float scrollOffset = dashScrollSpeed > 0f ? (Time.time * dashScrollSpeed) % spacing : 0f;
        float dist = Mathf.Max(0.15f, scrollOffset);

        int dashIndex = 0;
        int segIdx = 0;

        while (dist < totalLen && dashIndex < dashPool.Length && count >= 2)
        {
            while (segIdx < count - 2 && arcLengths[segIdx + 1] < dist)
                segIdx++;

            float segStartLen = arcLengths[segIdx];
            float segEndLen = arcLengths[segIdx + 1];
            float segSpan = segEndLen - segStartLen;

            Vector2 a = arcPoints[segIdx];
            Vector2 b = arcPoints[segIdx + 1];
            float frac = segSpan > 0.0001f ? Mathf.Clamp01((dist - segStartLen) / segSpan) : 0f;
            Vector2 pos = Vector2.Lerp(a, b, frac);
            Vector2 tangent = b - a;

            if (tangent.sqrMagnitude > 0.000001f)
            {
                SpriteRenderer sr = dashPool[dashIndex];
                sr.enabled = true;
                sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);

                float len = Mathf.Min(dashLength, Mathf.Max(0.05f, totalLen - dist));
                sr.transform.localScale = new Vector3(len, dashThickness, 1f);

                Color c = Color.Lerp(trajectoryColor, trajectoryEndColor, dist / Mathf.Max(0.01f, totalLen));
                c.a *= readyAlpha;
                sr.color = c;
                dashIndex++;
            }

            dist += spacing;
        }

        for (int i = dashIndex; i < dashPool.Length; i++)
        {
            if (dashPool[i] != null)
                dashPool[i].enabled = false;
        }

        if (landingMarker != null)
        {
            if (showLandingMarker && hitSomething)
            {
                landingMarker.enabled = true;
                landingMarker.transform.position = new Vector3(hitPoint.x, hitPoint.y, 0f);
                landingMarker.transform.localScale = Vector3.one * landingMarkerSize;
                Color markerColor = trajectoryColor;
                markerColor.a *= readyAlpha;
                landingMarker.color = markerColor;
            }
            else
            {
                landingMarker.enabled = false;
            }
        }
    }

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
