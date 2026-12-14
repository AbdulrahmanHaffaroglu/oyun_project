using UnityEngine;

/// <summary>Shared helpers for gadgets: runtime placeholder sprites and target classification.</summary>
public static class GadgetUtility
{
    public const string ForegroundSortingLayer = "foreground";

    private static Sprite square;
    private static Sprite circle;

    /// <summary>Assigns the foreground sorting layer so spawned visuals render in front of tiles/backgrounds.</summary>
    public static void ApplyForegroundSorting(Renderer renderer, int sortingOrder)
    {
        if (renderer == null) return;
        if (SortingLayer.NameToID(ForegroundSortingLayer) != 0)
            renderer.sortingLayerName = ForegroundSortingLayer;
        renderer.sortingOrder = sortingOrder;
    }

    /// <summary>White 1x1-unit square sprite, tint via SpriteRenderer.color.</summary>
    public static Sprite Square => square != null ? square : (square = BuildSprite(false));

    /// <summary>White 1-unit diameter circle sprite.</summary>
    public static Sprite Circle => circle != null ? circle : (circle = BuildSprite(true));

    /// <summary>True if the collider is (part of) an AI enemy: tagged Enemy, or stunnable / noise-listening.</summary>
    public static bool IsEnemy(Collider2D col)
    {
        if (col == null) return false;
        if (col.CompareTag("Enemy")) return true;
        Transform root = col.attachedRigidbody != null ? col.attachedRigidbody.transform : col.transform;
        if (root.CompareTag("Enemy")) return true;
        return col.GetComponentInParent<IStunnable>() != null || col.GetComponentInParent<IHearNoise>() != null;
    }

    public static bool IsPlayer(Collider2D col)
    {
        return col != null && (col.CompareTag("Player") || col.GetComponentInParent<PlayerMovement>() != null);
    }

    private static Sprite BuildSprite(bool round)
    {
        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = round ? "GadgetCircle" : "GadgetSquare"
        };

        Color32[] px = new Color32[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = !round || ((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r) <= r * r);
                px[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();

        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s.name = tex.name;
        return s;
    }
}
