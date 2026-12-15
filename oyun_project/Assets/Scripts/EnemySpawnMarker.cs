using UnityEngine;

public class EnemySpawnMarker : MonoBehaviour
{
    [Header("Enemy Placeholder")]
    [SerializeField] private string enemyType = "RoboDog";
    [SerializeField] private Color gizmoColor = new Color(1f, 0.3f, 0.2f, 0.9f);
    [Tooltip("Optional: assign the teammate's enemy prefab to auto-spawn at runtime once merged.")]
    [SerializeField] private GameObject enemyPrefab;

    public string EnemyType => enemyType;

    private void Start()
    {
        if (enemyPrefab != null)
        {
            Instantiate(enemyPrefab, transform.position, transform.rotation);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(transform.position, new Vector3(1.1f, 1.1f, 0.1f));

        Transform wpA = transform.Find("Waypoint_A");
        Transform wpB = transform.Find("Waypoint_B");
        if (wpA != null && wpB != null)
        {
            Gizmos.DrawLine(wpA.position, wpB.position);
            Gizmos.DrawWireSphere(wpA.position, 0.2f);
            Gizmos.DrawWireSphere(wpB.position, 0.2f);
        }
    }
}
