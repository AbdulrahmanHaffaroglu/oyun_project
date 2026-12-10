using UnityEngine;
using UnityEngine.Tilemaps;

[ExecuteAlways]
[RequireComponent(typeof(CompositeCollider2D))]
public class GroundColliderSync : MonoBehaviour
{
    private void OnEnable()
    {
        RefreshCollider();
    }

    public void RefreshCollider()
    {
        TilemapCollider2D tilemapCol = GetComponent<TilemapCollider2D>();
        if (tilemapCol != null)
            tilemapCol.ProcessTilemapChanges();

        CompositeCollider2D composite = GetComponent<CompositeCollider2D>();
        if (composite != null)
            composite.GenerateGeometry();
    }
}
