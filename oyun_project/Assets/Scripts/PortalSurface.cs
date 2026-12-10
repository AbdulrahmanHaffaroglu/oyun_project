using UnityEngine;

public class PortalSurface : MonoBehaviour
{
    [Tooltip("Direction a portal placed on this surface faces outward.")]
    [SerializeField] private Vector2 surfaceNormal = Vector2.left;

    public Vector2 SurfaceNormal => surfaceNormal.sqrMagnitude > 0.001f ? surfaceNormal.normalized : Vector2.left;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.65f, 1f, 0.8f);
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
            Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);

        Vector3 start = transform.position;
        Vector3 dir = (Vector3)SurfaceNormal;
        Gizmos.DrawLine(start, start + dir * 1.1f);
        Gizmos.DrawWireSphere(start + dir * 1.1f, 0.14f);
    }
}
