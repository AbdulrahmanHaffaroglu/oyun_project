#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click Unity Editor tool for Project X-Prime.
/// Creates the cyan gadget prefabs (StandingPlatformProjectile, PulseProjectile, DecoyDevice, TestEnemy_Robot)
/// under Assets/Prefabs/Gadgets/ and wires GadgetManager + all 3 gadgets onto Dr. Watt (Player).
/// </summary>
public static class GadgetsSetupEditor
{
    private const string PrefabFolder = "Assets/Prefabs/Gadgets";
    private const string StandingPlatformPrefabPath = PrefabFolder + "/StandingPlatformProjectile.prefab";
    private const string PulseProjectilePrefabPath = PrefabFolder + "/PulseProjectile.prefab";
    private const string DecoyDevicePrefabPath = PrefabFolder + "/DecoyDevice.prefab";
    private const string TestEnemyPrefabPath = PrefabFolder + "/TestEnemy_Robot.prefab";

    private const string IconStandingPlatformPath = "Assets/XPrime_Assets/Sprites/UI/icon_standing_platform.png";
    private const string IconPulseGunPath = "Assets/XPrime_Assets/Sprites/UI/icon_pulse_gun.png";
    private const string IconDecoyPath = "Assets/XPrime_Assets/Sprites/UI/icon_decoy.png";
    private const string RobotWalkSpritePath = "Assets/XPrime_Assets/Sprites/Enemies/robot_walk.png";
    private const string AlertIconSpritePath = "Assets/XPrime_Assets/Sprites/Enemies/alert_icon.png";

    private const string PulseAudioPath = "Assets/XPrime_Assets/Audio/SFX/pulse_gun.wav";
    private const string DecoyAudioPath = "Assets/XPrime_Assets/Audio/SFX/decoy.wav";
    private const string AlertAudioPath = "Assets/XPrime_Assets/Audio/SFX/robot_alert.wav";

    private static readonly Color TechCyan = new Color32(0x0F, 0xD6, 0xE0, 0xFF);
    private static readonly Color TechBlue = new Color32(0x17, 0x4F, 0x80, 0xFF);
    private static readonly Color TechCyanGlow = new Color32(0x0F, 0xD6, 0xE0, 0x55);

    private static readonly string[] LevelScenes =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
        "Assets/Scenes/BossBattle.unity"
    };

    [MenuItem("Tools/X-Prime/Setup Gadgets (Prefabs + Active Scene)")]
    public static void SetupPrefabsAndActiveScene()
    {
        EnsurePrefabs(out StandingPlatformProjectile platformPrefab, out PulseProjectile pulsePrefab, out DecoyDevice decoyPrefab);

        if (WireActiveScenePlayer(platformPrefab, pulsePrefab, decoyPrefab))
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[X-Prime] Gadget prefabs created and active scene Player wired.");
        }
    }

    [MenuItem("Tools/X-Prime/Setup Gadgets (Prefabs + All Level Scenes)")]
    public static void SetupPrefabsAndAllLevels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsurePrefabs(out StandingPlatformProjectile platformPrefab, out PulseProjectile pulsePrefab, out DecoyDevice decoyPrefab);

        string originalScene = SceneManager.GetActiveScene().path;
        int wiredCount = 0;

        for (int i = 0; i < LevelScenes.Length; i++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenes[i]) == null) continue;
            Scene scene = EditorSceneManager.OpenScene(LevelScenes[i], OpenSceneMode.Single);
            if (WireActiveScenePlayer(platformPrefab, pulsePrefab, decoyPrefab))
            {
                EditorSceneManager.SaveScene(scene);
                wiredCount++;
            }
        }

        if (!string.IsNullOrEmpty(originalScene))
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);

        Debug.Log($"[X-Prime] Wired GadgetManager + 3 gadgets onto Player across {wiredCount} level scene(s).");
    }

    private static void EnsurePrefabs(
        out StandingPlatformProjectile platformPrefab,
        out PulseProjectile pulsePrefab,
        out DecoyDevice decoyPrefab)
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(PrefabFolder);

        platformPrefab = CreateStandingPlatformPrefab();
        pulsePrefab = CreatePulseProjectilePrefab();
        decoyPrefab = CreateDecoyDevicePrefab();
        CreateTestEnemyPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static StandingPlatformProjectile CreateStandingPlatformPrefab()
    {
        GameObject root = new GameObject("StandingPlatformProjectile");
        try
        {
            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = LoadFirstSprite(IconStandingPlatformPath);
            body.color = TechCyan;
            body.drawMode = SpriteDrawMode.Sliced;
            body.size = new Vector2(0.5f, 0.5f);
            body.sortingOrder = 6;

            GameObject glowObj = new GameObject("Glow");
            glowObj.transform.SetParent(root.transform, false);
            SpriteRenderer glow = glowObj.AddComponent<SpriteRenderer>();
            glow.sprite = body.sprite;
            glow.color = TechCyanGlow;
            glow.drawMode = SpriteDrawMode.Sliced;
            glow.size = new Vector2(0.8f, 0.8f);
            glow.sortingOrder = 5;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.5f, 0.5f);
            box.isTrigger = true;

            PlatformEffector2D effector = root.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.enabled = false;

            StandingPlatformProjectile proj = root.AddComponent<StandingPlatformProjectile>();
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("glow").objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, StandingPlatformPrefabPath);
            return saved.GetComponent<StandingPlatformProjectile>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static PulseProjectile CreatePulseProjectilePrefab()
    {
        GameObject root = new GameObject("PulseProjectile");
        try
        {
            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = LoadFirstSprite(IconPulseGunPath);
            body.color = TechCyan;
            body.sortingOrder = 7;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
            circle.radius = 0.18f;
            circle.isTrigger = true;

            PulseProjectile proj = root.AddComponent<PulseProjectile>();
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("body").objectReferenceValue = body;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PulseAudioPath);
            if (clip != null) so.FindProperty("impactSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PulseProjectilePrefabPath);
            return saved.GetComponent<PulseProjectile>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static DecoyDevice CreateDecoyDevicePrefab()
    {
        GameObject root = new GameObject("DecoyDevice");
        try
        {
            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = LoadFirstSprite(IconDecoyPath);
            body.color = TechBlue;
            body.sortingOrder = 6;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
            circle.radius = 0.22f;
            circle.isTrigger = false;

            DecoyDevice device = root.AddComponent<DecoyDevice>();
            SerializedObject so = new SerializedObject(device);
            so.FindProperty("body").objectReferenceValue = body;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(DecoyAudioPath);
            if (clip != null) so.FindProperty("pulseSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, DecoyDevicePrefabPath);
            return saved.GetComponent<DecoyDevice>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void CreateTestEnemyPrefab()
    {
        GameObject root = new GameObject("TestEnemy_Robot");
        try
        {
            root.tag = "Enemy";

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFirstSprite(RobotWalkSpritePath);
            sr.sortingOrder = 5;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 1.2f);

            GameObject alertObj = new GameObject("AlertIcon");
            alertObj.transform.SetParent(root.transform, false);
            alertObj.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            SpriteRenderer alertSr = alertObj.AddComponent<SpriteRenderer>();
            alertSr.sprite = LoadFirstSprite(AlertIconSpritePath);
            alertSr.sortingOrder = 7;
            alertObj.SetActive(false);

            root.AddComponent<EnemyStunHandler>();
            NoiseInvestigator investigator = root.AddComponent<NoiseInvestigator>();

            SerializedObject so = new SerializedObject(investigator);
            so.FindProperty("investigateIndicator").objectReferenceValue = alertObj;
            AudioClip alertClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AlertAudioPath);
            if (alertClip != null) so.FindProperty("alertSound").objectReferenceValue = alertClip;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TestEnemyPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static bool WireActiveScenePlayer(
        StandingPlatformProjectile platformPrefab,
        PulseProjectile pulsePrefab,
        DecoyDevice decoyPrefab)
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();
        if (player == null)
        {
            Debug.LogWarning("[X-Prime] No PlayerMovement found in active scene.");
            return false;
        }

        GameObject playerObj = player.gameObject;
        Undo.RecordObject(playerObj, "Wire Player Gadgets");
        if (playerObj.CompareTag("Untagged"))
            playerObj.tag = "Player";

        GadgetManager manager = playerObj.GetComponent<GadgetManager>()
            ?? Undo.AddComponent<GadgetManager>(playerObj);

        Transform aimPivot = playerObj.transform.Find("AimPivot");
        if (aimPivot == null)
        {
            GameObject pivotObj = new GameObject("AimPivot");
            Undo.RegisterCreatedObjectUndo(pivotObj, "Create AimPivot");
            aimPivot = pivotObj.transform;
            aimPivot.SetParent(playerObj.transform, false);
            aimPivot.localPosition = Vector3.zero;
        }

        Transform muzzle = aimPivot.Find("Muzzle");
        if (muzzle == null)
        {
            GameObject muzzleObj = new GameObject("Muzzle");
            Undo.RegisterCreatedObjectUndo(muzzleObj, "Create Muzzle");
            muzzle = muzzleObj.transform;
            muzzle.SetParent(aimPivot, false);
            muzzle.localPosition = new Vector3(0.08f, 0f, 0f);
        }

        Transform holder = playerObj.transform.Find("Gadgets");
        if (holder == null)
        {
            GameObject holderObj = new GameObject("Gadgets");
            Undo.RegisterCreatedObjectUndo(holderObj, "Create Gadgets Holder");
            holder = holderObj.transform;
            holder.SetParent(playerObj.transform, false);
        }

        StandingPlatformGadget platformGadget = holder.GetComponent<StandingPlatformGadget>()
            ?? Undo.AddComponent<StandingPlatformGadget>(holder.gameObject);
        ConfigureGadget(platformGadget, "Standing Platform", LoadFirstSprite(IconStandingPlatformPath), 0.4f, null);
        SetObjectField(platformGadget, "projectilePrefab", platformPrefab);

        PulseGunGadget pulseGadget = holder.GetComponent<PulseGunGadget>()
            ?? Undo.AddComponent<PulseGunGadget>(holder.gameObject);
        ConfigureGadget(pulseGadget, "Pulse Gun", LoadFirstSprite(IconPulseGunPath), 0.75f,
            AssetDatabase.LoadAssetAtPath<AudioClip>(PulseAudioPath));
        SetObjectField(pulseGadget, "projectilePrefab", pulsePrefab);

        DecoyGadget decoyGadget = holder.GetComponent<DecoyGadget>()
            ?? Undo.AddComponent<DecoyGadget>(holder.gameObject);
        ConfigureGadget(decoyGadget, "Decoy", LoadFirstSprite(IconDecoyPath), 1.2f,
            AssetDatabase.LoadAssetAtPath<AudioClip>(DecoyAudioPath));
        SetObjectField(decoyGadget, "decoyPrefab", decoyPrefab);

        SerializedObject managerSO = new SerializedObject(manager);
        SerializedProperty listProp = managerSO.FindProperty("gadgets");
        listProp.ClearArray();
        Gadget[] ordered = { platformGadget, pulseGadget, decoyGadget };
        for (int i = 0; i < ordered.Length; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
        }

        managerSO.FindProperty("aimPivot").objectReferenceValue = aimPivot;
        managerSO.FindProperty("muzzle").objectReferenceValue = muzzle;

        GameHUD hud = Object.FindFirstObjectByType<GameHUD>();
        if (hud != null)
            managerSO.FindProperty("hud").objectReferenceValue = hud;

        managerSO.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        return true;
    }

    private static void ConfigureGadget(Gadget gadget, string displayName, Sprite icon, float cooldown, AudioClip fireClip)
    {
        SerializedObject so = new SerializedObject(gadget);
        so.FindProperty("gadgetName").stringValue = displayName;
        if (icon != null) so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("cooldown").floatValue = cooldown;
        if (fireClip != null) so.FindProperty("fireSound").objectReferenceValue = fireClip;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(gadget);
    }

    private static void SetObjectField(Object target, string fieldName, Object value)
    {
        if (target == null || value == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite s) return s;
        }
        return null;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        int lastSlash = folderPath.LastIndexOf('/');
        AssetDatabase.CreateFolder(folderPath.Substring(0, lastSlash), folderPath.Substring(lastSlash + 1));
    }
}
#endif
