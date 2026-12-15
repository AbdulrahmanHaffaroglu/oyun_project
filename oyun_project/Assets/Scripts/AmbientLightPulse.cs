using UnityEngine;

public class AmbientLightPulse : MonoBehaviour
{
    [Header("Pulse Settings")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Color baseColor = new Color(0.25f, 0.9f, 1f, 1f);
    [Range(0f, 1f)]
    [SerializeField] private float minAlpha = 0.25f;
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 0.75f;
    [SerializeField] private float pulseSpeed = 1.4f;
    [SerializeField] private float phaseOffset = 0f;

    [Header("Optional Flicker")]
    [SerializeField] private bool useSubtleFlicker = false;
    [SerializeField] private float flickerStrength = 0.12f;

    [Header("Optional Subtle Drift")]
    [SerializeField] private Vector2 driftAmplitude = Vector2.zero;
    [SerializeField] private float driftSpeed = 0.5f;

    private Vector3 startLocalPosition;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();

        startLocalPosition = transform.localPosition;
    }

    private void Update()
    {
        float t = Time.time * pulseSpeed + phaseOffset;

        if (targetRenderer != null)
        {
            float wave = (Mathf.Sin(t) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, wave);

            if (useSubtleFlicker)
            {
                float noise = Mathf.PerlinNoise(Time.time * 9f + phaseOffset, 0.37f) - 0.5f;
                alpha = Mathf.Clamp01(alpha + noise * flickerStrength);
            }

            Color c = baseColor;
            c.a = alpha;
            targetRenderer.color = c;
        }

        if (driftAmplitude.sqrMagnitude > 0f)
        {
            float dx = Mathf.Sin(Time.time * driftSpeed + phaseOffset) * driftAmplitude.x;
            float dy = Mathf.Cos(Time.time * driftSpeed * 0.8f + phaseOffset) * driftAmplitude.y;
            transform.localPosition = startLocalPosition + new Vector3(dx, dy, 0f);
        }
    }
}
