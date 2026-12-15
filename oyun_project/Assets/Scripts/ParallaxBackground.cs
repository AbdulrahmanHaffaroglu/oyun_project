using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxBackground : MonoBehaviour
{
    [Header("Camera Reference")]
    [SerializeField] private Transform cameraTransform;

    [Header("Parallax Settings")]
    [Tooltip("0 = static in world, 1 = locked to camera. 0.65 - 0.85 gives smooth depth across wide levels.")]
    [Range(0f, 1f)]
    [SerializeField] private float parallaxEffect = 0.72f;

    [Range(0f, 1f)]
    [SerializeField] private float verticalParallaxEffect = 0.85f;

    [Tooltip("Prevents empty camera edges from ever showing if the sprite is smaller than the parallax drift.")]
    [SerializeField] private bool clampToCameraEdges = true;

    private Camera targetCamera;
    private SpriteRenderer spriteRenderer;
    private Vector3 anchorPosition;

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
            targetCamera = cameraTransform.GetComponent<Camera>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        anchorPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null) return;

        Vector3 camPos = cameraTransform.position;
        float targetX = anchorPosition.x + (camPos.x - anchorPosition.x) * parallaxEffect;
        float targetY = anchorPosition.y + (camPos.y - anchorPosition.y) * verticalParallaxEffect;

        if (clampToCameraEdges && targetCamera != null && spriteRenderer != null && spriteRenderer.sprite != null)
        {
            float camHalfH = targetCamera.orthographicSize;
            float camHalfW = camHalfH * targetCamera.aspect;
            Vector3 extents = spriteRenderer.bounds.extents;

            if (extents.x > camHalfW)
            {
                float maxOffsetX = extents.x - camHalfW;
                targetX = Mathf.Clamp(targetX, camPos.x - maxOffsetX, camPos.x + maxOffsetX);
            }
            else
            {
                targetX = camPos.x;
            }

            if (extents.y > camHalfH)
            {
                float maxOffsetY = extents.y - camHalfH;
                targetY = Mathf.Clamp(targetY, camPos.y - maxOffsetY, camPos.y + maxOffsetY);
            }
            else
            {
                targetY = camPos.y;
            }
        }

        transform.position = new Vector3(targetX, targetY, anchorPosition.z);
    }
}
