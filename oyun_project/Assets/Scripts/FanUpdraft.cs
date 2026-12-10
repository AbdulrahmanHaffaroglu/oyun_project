using UnityEngine;

public class FanUpdraft : MonoBehaviour
{
    [Header("Updraft Settings")]
    [SerializeField] private bool isPowered = false;
    [SerializeField] private float updraftAcceleration = 55f;
    [SerializeField] private float maxRiseSpeed = 11f;

    [Header("Visuals (Optional)")]
    [SerializeField] private GameObject airflowVisual;
    [SerializeField] private SpriteRenderer fanRenderer;
    [SerializeField] private Color poweredColor = new Color(0.25f, 0.88f, 0.95f, 0.35f);
    [SerializeField] private Color offColor = new Color(0.35f, 0.42f, 0.50f, 0.12f);

    private void Start()
    {
        ApplyVisuals();
    }

    public void SetPowered(bool powered)
    {
        isPowered = powered;
        ApplyVisuals();
    }

    public void TogglePower()
    {
        SetPowered(!isPowered);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isPowered) return;

        Rigidbody2D rb = other.attachedRigidbody;
        if (rb == null) return;

        float targetY = Mathf.Min(rb.linearVelocity.y + updraftAcceleration * Time.fixedDeltaTime, maxRiseSpeed);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, targetY);
    }

    private void ApplyVisuals()
    {
        if (airflowVisual != null)
            airflowVisual.SetActive(isPowered);

        if (fanRenderer != null)
            fanRenderer.color = isPowered ? poweredColor : offColor;
    }
}
