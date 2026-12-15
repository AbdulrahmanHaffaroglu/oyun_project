using UnityEngine;

public class ShieldPylon : MonoBehaviour, IStunnable
{
    [Header("Pylon Setup")]
    [SerializeField] private XPrimeBossController bossController;
    [SerializeField] private bool overloadOnPulse = true;
    [SerializeField] private bool overloadOnLaser = true;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer[] coreRenderers;
    [SerializeField] private SpriteRenderer indicatorRenderer;
    [SerializeField] private Color activeCoreColor = new Color(1f, 0.45f, 0.18f, 1f);
    [SerializeField] private Color overloadedCoreColor = new Color(0.22f, 0.65f, 0.78f, 0.45f);
    [SerializeField] private Color activeIndicatorColor = new Color(1f, 0.35f, 0.18f, 1f);
    [SerializeField] private Color overloadedIndicatorColor = new Color(0.25f, 0.92f, 0.96f, 1f);
    [SerializeField] private AudioClip overloadSound;

    private bool isOverloaded;

    public bool IsOverloaded => isOverloaded;
    public bool IsStunned => isOverloaded;

    private void Start()
    {
        ApplyVisuals();
    }

    public void Overload()
    {
        if (isOverloaded) return;
        isOverloaded = true;

        ApplyVisuals();

        if (overloadSound != null)
            AudioSource.PlayClipAtPoint(overloadSound, transform.position);

        if (bossController != null)
            bossController.OnPylonOverloaded(this);
    }

    public void OnLaserHit()
    {
        if (overloadOnLaser)
            Overload();
    }

    public void Stun(float duration, Vector2 source)
    {
        if (overloadOnPulse)
            Overload();
    }

    public void DisableTemporarily(float duration)
    {
        if (overloadOnPulse)
            Overload();
    }

    [ContextMenu("Test Overload")]
    public void TestOverload()
    {
        Overload();
    }

    private void ApplyVisuals()
    {
        if (coreRenderers != null)
        {
            Color c = isOverloaded ? overloadedCoreColor : activeCoreColor;
            for (int i = 0; i < coreRenderers.Length; i++)
            {
                if (coreRenderers[i] != null)
                    coreRenderers[i].color = c;
            }
        }

        if (indicatorRenderer != null)
            indicatorRenderer.color = isOverloaded ? overloadedIndicatorColor : activeIndicatorColor;
    }
}
