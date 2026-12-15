using UnityEngine;

/// <summary>Shared helpers for gadgets: runtime placeholder sprites and target classification.</summary>
public static class GadgetUtility
{
    public const string ForegroundSortingLayer = "foreground";

    private static Sprite square;
    private static Sprite circle;
    private static Sprite miniShield;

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

    /// <summary>16x16 pixel-art cyan/blue sci-fi mini shield emblem for the orbiting PlayerShield and HUD.</summary>
    public static Sprite MiniShield => miniShield != null ? miniShield : (miniShield = BuildMiniShieldSprite());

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

    private static Sprite BuildMiniShieldSprite()
    {
        const int size = 16;
        string[] rows =
        {
            "................",
            "....CCCCCCCC....",
            "..CCBBBBBBBBCC..",
            ".CBBWWLBBBBBBBC.",
            ".CBBWBBBBBBBBBC.",
            ".CBBWBBBBBBBBBC.",
            ".CBBBBBBBBBBBBC.",
            ".CBBBBBBBBBBBBC.",
            ".CBBBBBBBBBBBBC.",
            "..CBBBBBBBBBBC..",
            "..CBBBBBBBBBBC..",
            "...CBBBBBBBBC...",
            "....CBBBBBBC....",
            ".....CBBBBC.....",
            "......CCCC......",
            "................"
        };

        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 cyan = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
        Color32 blue = new Color32(0x17, 0x4F, 0x80, 0xFF);
        Color32 whiteHi = new Color32(0xD8, 0xFF, 0xFF, 0xFF);
        Color32 cyanHi = new Color32(0x4D, 0xF4, 0xFF, 0xFF);

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "MiniShield"
        };

        Color32[] px = new Color32[size * size];
        for (int row = 0; row < size; row++)
        {
            int y = size - 1 - row;
            string line = rows[row];
            for (int x = 0; x < size; x++)
            {
                char ch = line[x];
                px[y * size + x] = ch == 'C' ? cyan : ch == 'B' ? blue : ch == 'W' ? whiteHi : ch == 'L' ? cyanHi : clear;
            }
        }
        tex.SetPixels32(px);
        tex.Apply();

        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s.name = tex.name;
        return s;
    }
}
