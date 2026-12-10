using UnityEngine;

public class LightBridgeAnchor : MonoBehaviour
{
    [Tooltip("Optional paired anchor on the opposite side of the gap.")]
    [SerializeField] private LightBridgeAnchor targetAnchor;

    public Vector2 AnchorPosition => transform.position;
    public LightBridgeAnchor TargetAnchor => targetAnchor;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.95f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, 0.25f);

        if (targetAnchor != null)
            Gizmos.DrawLine(transform.position, targetAnchor.transform.position);
    }
}
