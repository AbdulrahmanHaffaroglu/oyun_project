using UnityEngine;

public class HookableSurface : MonoBehaviour
{
    [SerializeField] private Transform customHookPoint;

    private Collider2D surfaceCollider;

    private void Awake()
    {
        surfaceCollider = GetComponent<Collider2D>();
    }

    public Vector2 GetHookPoint(Vector2 fromPosition)
    {
        if (customHookPoint != null)
            return customHookPoint.position;

        if (surfaceCollider != null)
            return surfaceCollider.ClosestPoint(fromPosition);

        return transform.position;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.25f, 0.9f, 0.95f, 0.65f);
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
            Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);
        else
            Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
