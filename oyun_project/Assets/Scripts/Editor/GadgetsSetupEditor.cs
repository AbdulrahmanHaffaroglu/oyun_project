#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click Unity Editor tool for Project X-Prime.
/// Imports and slices the Assets/Sprites/Weapons/ pack (32 PPU, Point, Uncompressed),
/// creates the gadget prefabs under Assets/Prefabs/Gadgets/, and wires GadgetManager +
/// GunPivot + all 3 gadgets onto Dr. Watt (Player).
/// </summary>
public static class GadgetsSetupEditor
{
    private const string WeaponsFolder = "Assets/Sprites/Weapons";
    private const string PrefabFolder = "Assets/Prefabs/Gadgets";
    private const string StandingPlatformPrefabPath = PrefabFolder + "/StandingPlatformProjectile.prefab";
    private const string PulseProjectilePrefabPath = PrefabFolder + "/PulseProjectile.prefab";
    private const string DecoyDevicePrefabPath = PrefabFolder + "/DecoyDevice.prefab";
    private const string PlayerShieldPrefabPath = PrefabFolder + "/PlayerShield.prefab";
    private const string TestEnemyPrefabPath = PrefabFolder + "/TestEnemy_Robot.prefab";

    private const string GunPlatformPath = WeaponsFolder + "/gun_platform.png";
    private const string PlatformBulletPath = WeaponsFolder + "/platform_bullet.png";
    private const string PlatformFormPath = WeaponsFolder + "/platform_form.png";
    private const string PlatformActivePath = WeaponsFolder + "/platform_active.png";
    private const string PlatformFadingPath = WeaponsFolder + "/platform_fading.png";

    private const string GunPulsePath = WeaponsFolder + "/gun_pulse.png";
    private const string GunPulseRechargingPath = WeaponsFolder + "/gun_pulse_recharging.png";
    private const string PulseBoltPath = WeaponsFolder + "/pulse_bolt.png";
    private const string StunEffectPath = WeaponsFolder + "/stun_effect.png";

    private const string DecoyHandPath = WeaponsFolder + "/decoy_hand.png";
    private const string DecoyThrownPath = WeaponsFolder + "/decoy_thrown.png";
    private const string DecoyActivePath = WeaponsFolder + "/decoy_active.png";
    private const string DecoySoundwavePath = WeaponsFolder + "/decoy_soundwave.png";
    private const string IconShieldPath = WeaponsFolder + "/icon_shield.png";

    private const string EnemyPrefabFolder = "Assets/Prefabs/Enemies";
    private const string DestroyedRobotPrefabPath = EnemyPrefabFolder + "/DestroyedRobot.prefab";
    private const string PatrolRobotPrefabPath = EnemyPrefabFolder + "/PatrolRobot.prefab";
    private const string BrokenRobotIdleSpritePath = "Assets/XPrime_Assets/Sprites/Enemies/robot_broken_idle.png";
    private const string BrokenRobotControllerPath = "Assets/XPrime_Assets/Sprites/Enemies/BrokenRobot.controller";
    private const string RobotControllerPath = "Assets/XPrime_Assets/Sprites/Enemies/Robot.controller";
    private const string RobotWalkSpritePath = "Assets/XPrime_Assets/Sprites/Enemies/robot_walk.png";
    private const string AlertIconSpritePath = "Assets/XPrime_Assets/Sprites/Enemies/alert_icon.png";

    private const string PulseAudioPath = "Assets/XPrime_Assets/Audio/SFX/pulse_gun.wav";
    private const string DecoyAudioPath = "Assets/XPrime_Assets/Audio/SFX/decoy.wav";
    private const string AlertAudioPath = "Assets/XPrime_Assets/Audio/SFX/robot_alert.wav";

    private static readonly string[] LevelScenes =
    {
        "Assets/Scenes/Level1.unity",
        "Assets/Scenes/Level2.unity",
        "Assets/Scenes/Level3.unity",
        "Assets/Scenes/Level4.unity",
        "Assets/Scenes/BossBattle.unity"
    };

    [MenuItem("Tools/X-Prime/Import & Slice Weapon Sprites")]
    public static void ImportAndSliceWeaponSprites()
    {
        AssetDatabase.Refresh();

        // Hand-held weapons (grip pivot at 0.25, 0.3)
        Vector2 handPivot = new Vector2(0.25f, 0.3f);
        ConfigureSingleSprite(GunPlatformPath, SpriteAlignment.Custom, handPivot);
        ConfigureSingleSprite(GunPulsePath, SpriteAlignment.Custom, handPivot);
        ConfigureSingleSprite(GunPulseRechargingPath, SpriteAlignment.Custom, handPivot);
        ConfigureSingleSprite(DecoyHandPath, SpriteAlignment.Custom, handPivot);

        // Single-frame active platform & shield icon
        ConfigureSingleSprite(PlatformActivePath, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));
        ConfigureSingleSprite(IconShieldPath, SpriteAlignment.Center, new Vector2(0.5f, 0.5f));

        // Multi-frame strips (slice by cell size)
        ConfigureSlicedStrip(PlatformBulletPath, 16, 8, 2);
        ConfigureSlicedStrip(PlatformFormPath, 64, 16, 3);
        ConfigureSlicedStrip(PlatformFadingPath, 64, 16, 2);
        ConfigureSlicedStrip(PulseBoltPath, 16, 16, 2);
        ConfigureSlicedStrip(StunEffectPath, 32, 32, 3);
        ConfigureSlicedStrip(DecoyThrownPath, 16, 16, 4);
        ConfigureSlicedStrip(DecoyActivePath, 16, 16, 2);
        ConfigureSlicedStrip(DecoySoundwavePath, 48, 48, 3);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[X-Prime] Weapon sprites imported and sliced (32 PPU, Point, Uncompressed).");
    }

    [MenuItem("Tools/X-Prime/Setup Gadgets (Prefabs + Active Scene)")]
    public static void SetupPrefabsAndActiveScene()
    {
        ImportAndSliceWeaponSprites();
        EnsurePrefabs(out StandingPlatformProjectile platformPrefab, out PulseProjectile pulsePrefab, out DecoyDevice decoyPrefab, out PlayerShield shieldPrefab);

        if (WireActiveScenePlayer(platformPrefab, pulsePrefab, decoyPrefab, shieldPrefab))
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[X-Prime] Weapon sprites sliced, gadget prefabs created, and active scene Player wired.");
        }
    }

    [MenuItem("Tools/X-Prime/Setup Gadgets (Prefabs + All Level Scenes)")]
    public static void SetupPrefabsAndAllLevels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ImportAndSliceWeaponSprites();
        EnsurePrefabs(out StandingPlatformProjectile platformPrefab, out PulseProjectile pulsePrefab, out DecoyDevice decoyPrefab, out PlayerShield shieldPrefab);

        string originalScene = SceneManager.GetActiveScene().path;
        int wiredCount = 0;

        for (int i = 0; i < LevelScenes.Length; i++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScenes[i]) == null) continue;
            Scene scene = EditorSceneManager.OpenScene(LevelScenes[i], OpenSceneMode.Single);
            if (WireActiveScenePlayer(platformPrefab, pulsePrefab, decoyPrefab, shieldPrefab))
            {
                EditorSceneManager.SaveScene(scene);
                wiredCount++;
            }
        }

        if (!string.IsNullOrEmpty(originalScene))
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);

        Debug.Log($"[X-Prime] Wired GadgetManager + GunPivot + 4 gadgets across {wiredCount} level scene(s).");
    }

    [MenuItem("Tools/X-Prime/Create Enemy Prefabs (DestroyedRobot + PatrolRobot)")]
    public static void CreateEnemyPrefabs()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(EnemyPrefabFolder);

        CreateRobotEnemyPrefab(
            "DestroyedRobot",
            DestroyedRobotPrefabPath,
            BrokenRobotIdleSpritePath,
            BrokenRobotControllerPath,
            new Vector2(-0.01f, 0f),
            isDestroyed: true);

        CreateRobotEnemyPrefab(
            "PatrolRobot",
            PatrolRobotPrefabPath,
            RobotWalkSpritePath,
            RobotControllerPath,
            Vector2.zero,
            isDestroyed: false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[X-Prime] Created DestroyedRobot.prefab and PatrolRobot.prefab at (10,10,10) scale under Assets/Prefabs/Enemies/.");
    }

    private static void CreateRobotEnemyPrefab(
        string name,
        string prefabPath,
        string defaultSpritePath,
        string controllerPath,
        Vector2 colliderOffset,
        bool isDestroyed)
    {
        GameObject root = new GameObject(name);
        try
        {
            root.tag = "Enemy";
            root.transform.localScale = new Vector3(10f, 10f, 10f);

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFirstSprite(defaultSpritePath);
            GadgetUtility.ApplyForegroundSorting(sr, 5);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 4f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D box = root.AddComponent<BoxCollider2D>();
            box.offset = colliderOffset;
            box.size = new Vector2(0.11f, 0.15f);

            Animator anim = root.AddComponent<Animator>();
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            if (controller != null) anim.runtimeAnimatorController = controller;

            GameObject alertObj = new GameObject("AlertIcon");
            alertObj.transform.SetParent(root.transform, false);
            alertObj.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            alertObj.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            SpriteRenderer alertSr = alertObj.AddComponent<SpriteRenderer>();
            alertSr.sprite = LoadFirstSprite(AlertIconSpritePath);
            GadgetUtility.ApplyForegroundSorting(alertSr, 7);
            alertObj.SetActive(false);

            AudioClip alertClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AlertAudioPath);

            EnemyStunHandler stun = root.AddComponent<EnemyStunHandler>();
            SerializedObject stunSO = new SerializedObject(stun);
            SetSpriteArray(stunSO.FindProperty("stunEffectFrames"), LoadSortedSprites(StunEffectPath));
            SerializedProperty hideProp = stunSO.FindProperty("hideWhileStunned");
            hideProp.ClearArray();
            hideProp.InsertArrayElementAtIndex(0);
            hideProp.GetArrayElementAtIndex(0).objectReferenceValue = alertObj;
            stunSO.FindProperty("stunEffectOffset").vector2Value = new Vector2(0f, 1.0f);
            stunSO.ApplyModifiedPropertiesWithoutUndo();

            MonoBehaviour ai;
            if (isDestroyed)
            {
                DestroyedRobotAI destroyedAI = root.AddComponent<DestroyedRobotAI>();
                SerializedObject aiSO = new SerializedObject(destroyedAI);
                aiSO.FindProperty("alertIcon").objectReferenceValue = alertObj;
                if (alertClip != null) aiSO.FindProperty("alertSound").objectReferenceValue = alertClip;
                aiSO.ApplyModifiedPropertiesWithoutUndo();
                ai = destroyedAI;
            }
            else
            {
                PatrolRobotAI patrolAI = root.AddComponent<PatrolRobotAI>();
                SerializedObject aiSO = new SerializedObject(patrolAI);
                aiSO.FindProperty("alertIcon").objectReferenceValue = alertObj;
                if (alertClip != null) aiSO.FindProperty("alertSound").objectReferenceValue = alertClip;
                aiSO.ApplyModifiedPropertiesWithoutUndo();
                ai = patrolAI;
            }

            NoiseInvestigator investigator = root.AddComponent<NoiseInvestigator>();
            SerializedObject invSO = new SerializedObject(investigator);
            SerializedProperty patrolProp = invSO.FindProperty("patrolBehaviours");
            patrolProp.ClearArray();
            patrolProp.InsertArrayElementAtIndex(0);
            patrolProp.GetArrayElementAtIndex(0).objectReferenceValue = ai;
            invSO.FindProperty("investigateSpeed").floatValue = isDestroyed ? 1.8f : 3.2f;
            invSO.FindProperty("investigateIndicator").objectReferenceValue = alertObj;
            if (alertClip != null) invSO.FindProperty("alertSound").objectReferenceValue = alertClip;
            invSO.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void ConfigureSingleSprite(string assetPath, SpriteAlignment alignment, Vector2 pivot)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[X-Prime] Sprite not found at '{assetPath}'.");
            return;
        }

        ApplyCommonSpriteSettings(importer, SpriteImportMode.Single);

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)alignment;
        settings.spritePivot = pivot;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
    }

    private static void ConfigureSlicedStrip(string assetPath, int cellWidth, int cellHeight, int frameCount)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[X-Prime] Sprite strip not found at '{assetPath}'.");
            return;
        }

        ApplyCommonSpriteSettings(importer, SpriteImportMode.Multiple);
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            Debug.LogWarning($"[X-Prime] Could not open SpriteDataProvider for '{assetPath}'.");
            return;
        }

        dataProvider.InitSpriteEditorDataProvider();

        string baseName = Path.GetFileNameWithoutExtension(assetPath);
        SpriteRect[] rects = new SpriteRect[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            rects[i] = new SpriteRect
            {
                name = $"{baseName}_{i}",
                rect = new Rect(i * cellWidth, 0, cellWidth, cellHeight),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = GUID.Generate()
            };
        }

        dataProvider.SetSpriteRects(rects);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static void ApplyCommonSpriteSettings(TextureImporter importer, SpriteImportMode mode)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = mode;
        importer.spritePixelsPerUnit = 32f;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
    }

    private static void EnsurePrefabs(
        out StandingPlatformProjectile platformPrefab,
        out PulseProjectile pulsePrefab,
        out DecoyDevice decoyPrefab,
        out PlayerShield shieldPrefab)
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(PrefabFolder);

        platformPrefab = CreateStandingPlatformPrefab();
        pulsePrefab = CreatePulseProjectilePrefab();
        decoyPrefab = CreateDecoyDevicePrefab();
        shieldPrefab = CreatePlayerShieldPrefab();
        CreateTestEnemyPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static StandingPlatformProjectile CreateStandingPlatformPrefab()
    {
        GameObject root = new GameObject("StandingPlatformProjectile");
        try
        {
            Sprite[] bulletSprites = LoadSortedSprites(PlatformBulletPath);
            Sprite[] formSprites = LoadSortedSprites(PlatformFormPath);
            Sprite activeSpr = LoadFirstSprite(PlatformActivePath);
            Sprite[] fadingSprites = LoadSortedSprites(PlatformFadingPath);

            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = bulletSprites.Length > 0 ? bulletSprites[0] : activeSpr;
            body.color = Color.white;
            body.drawMode = SpriteDrawMode.Simple;
            GadgetUtility.ApplyForegroundSorting(body, 6);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.5f, 0.25f);
            box.isTrigger = true;

            PlatformEffector2D effector = root.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.enabled = false;

            StandingPlatformProjectile proj = root.AddComponent<StandingPlatformProjectile>();
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("body").objectReferenceValue = body;
            SetSpriteArray(so.FindProperty("bulletFrames"), bulletSprites);
            SetSpriteArray(so.FindProperty("formFrames"), formSprites);
            so.FindProperty("activeSprite").objectReferenceValue = activeSpr;
            SetSpriteArray(so.FindProperty("fadingFrames"), fadingSprites);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, StandingPlatformPrefabPath);
            return saved.GetComponent<StandingPlatformProjectile>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static PulseProjectile CreatePulseProjectilePrefab()
    {
        GameObject root = new GameObject("PulseProjectile");
        try
        {
            Sprite[] boltSprites = LoadSortedSprites(PulseBoltPath);

            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = boltSprites.Length > 0 ? boltSprites[0] : null;
            body.color = Color.white;
            GadgetUtility.ApplyForegroundSorting(body, 7);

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
            SetSpriteArray(so.FindProperty("boltFrames"), boltSprites);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(PulseAudioPath);
            if (clip != null) so.FindProperty("impactSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PulseProjectilePrefabPath);
            return saved.GetComponent<PulseProjectile>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static DecoyDevice CreateDecoyDevicePrefab()
    {
        GameObject root = new GameObject("DecoyDevice");
        try
        {
            Sprite[] thrownSprites = LoadSortedSprites(DecoyThrownPath);
            Sprite[] activeSprites = LoadSortedSprites(DecoyActivePath);
            Sprite[] soundwaveSprites = LoadSortedSprites(DecoySoundwavePath);

            SpriteRenderer body = root.AddComponent<SpriteRenderer>();
            body.sprite = thrownSprites.Length > 0 ? thrownSprites[0] : LoadFirstSprite(DecoyHandPath);
            body.color = Color.white;
            GadgetUtility.ApplyForegroundSorting(body, 6);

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
            SetSpriteArray(so.FindProperty("thrownFrames"), thrownSprites);
            SetSpriteArray(so.FindProperty("activeFrames"), activeSprites);
            SetSpriteArray(so.FindProperty("soundwaveFrames"), soundwaveSprites);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(DecoyAudioPath);
            if (clip != null) so.FindProperty("pulseSound").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, DecoyDevicePrefabPath);
            return saved.GetComponent<DecoyDevice>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static PlayerShield CreatePlayerShieldPrefab()
    {
        GameObject root = new GameObject("PlayerShield");
        try
        {
            CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
            circle.radius = 1.35f;
            circle.isTrigger = true;

            PlayerShield shield = root.AddComponent<PlayerShield>();
            SerializedObject so = new SerializedObject(shield);
            so.FindProperty("maxHits").intValue = 3;
            so.FindProperty("duration").floatValue = 0f;
            Sprite shieldSpr = LoadFirstSprite(IconShieldPath);
            if (shieldSpr != null) so.FindProperty("shieldIconSprite").objectReferenceValue = shieldSpr;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PlayerShieldPrefabPath);
            return saved.GetComponent<PlayerShield>();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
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
            GadgetUtility.ApplyForegroundSorting(sr, 5);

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
            GadgetUtility.ApplyForegroundSorting(alertSr, 7);
            alertObj.SetActive(false);

            EnemyStunHandler stun = root.AddComponent<EnemyStunHandler>();
            SerializedObject stunSO = new SerializedObject(stun);
            SetSpriteArray(stunSO.FindProperty("stunEffectFrames"), LoadSortedSprites(StunEffectPath));
            stunSO.ApplyModifiedPropertiesWithoutUndo();

            NoiseInvestigator investigator = root.AddComponent<NoiseInvestigator>();
            SerializedObject invSO = new SerializedObject(investigator);
            invSO.FindProperty("investigateIndicator").objectReferenceValue = alertObj;
            AudioClip alertClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AlertAudioPath);
            if (alertClip != null) invSO.FindProperty("alertSound").objectReferenceValue = alertClip;
            invSO.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, TestEnemyPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static bool WireActiveScenePlayer(
        StandingPlatformProjectile platformPrefab,
        PulseProjectile pulsePrefab,
        DecoyDevice decoyPrefab,
        PlayerShield shieldPrefab)
    {
        PlayerMovement player = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>();
        if (player == null)
        {
            Debug.LogWarning("[X-Prime] No PlayerMovement found in active scene.");
            return false;
        }

        GameObject playerObj = player.gameObject;
        Undo.RecordObject(playerObj, "Wire Player Gadgets");
        if (playerObj.CompareTag("Untagged"))
            playerObj.tag = "Player";

        GadgetManager manager = playerObj.GetComponent<GadgetManager>();
        if (manager == null) manager = Undo.AddComponent<GadgetManager>(playerObj);

        Transform gunPivot = playerObj.transform.Find("GunPivot");
        if (gunPivot == null) gunPivot = playerObj.transform.Find("AimPivot");
        if (gunPivot == null)
        {
            GameObject pivotObj = new GameObject("GunPivot");
            Undo.RegisterCreatedObjectUndo(pivotObj, "Create GunPivot");
            gunPivot = pivotObj.transform;
            gunPivot.SetParent(playerObj.transform, false);
        }
        else
        {
            Undo.RecordObject(gunPivot.gameObject, "Configure GunPivot");
            gunPivot.name = "GunPivot";
        }

        float invScale = 1f / Mathf.Max(0.01f, Mathf.Abs(playerObj.transform.localScale.x));
        gunPivot.localPosition = new Vector3(0.03f, -0.01f, 0f);
        gunPivot.localScale = new Vector3(invScale, invScale, 1f);

        SpriteRenderer gunRenderer = gunPivot.GetComponent<SpriteRenderer>();
        if (gunRenderer == null) gunRenderer = Undo.AddComponent<SpriteRenderer>(gunPivot.gameObject);
        GadgetUtility.ApplyForegroundSorting(gunRenderer, 6);

        Transform muzzle = gunPivot.Find("Muzzle");
        if (muzzle == null)
        {
            GameObject muzzleObj = new GameObject("Muzzle");
            Undo.RegisterCreatedObjectUndo(muzzleObj, "Create Muzzle");
            muzzle = muzzleObj.transform;
            muzzle.SetParent(gunPivot, false);
        }
        muzzle.localPosition = new Vector3(0.75f, 0.05f, 0f);

        Transform holder = playerObj.transform.Find("Gadgets");
        if (holder == null)
        {
            GameObject holderObj = new GameObject("Gadgets");
            Undo.RegisterCreatedObjectUndo(holderObj, "Create Gadgets Holder");
            holder = holderObj.transform;
            holder.SetParent(playerObj.transform, false);
        }

        Sprite gunPlatformSprite = LoadFirstSprite(GunPlatformPath);
        Sprite gunPulseSprite = LoadFirstSprite(GunPulsePath);
        Sprite gunPulseRechargingSprite = LoadFirstSprite(GunPulseRechargingPath);
        Sprite decoyHandSprite = LoadFirstSprite(DecoyHandPath);
        Sprite shieldIconSprite = LoadFirstSprite(IconShieldPath);

        StandingPlatformGadget platformGadget = holder.GetComponent<StandingPlatformGadget>();
        if (platformGadget == null) platformGadget = Undo.AddComponent<StandingPlatformGadget>(holder.gameObject);
        ConfigureGadget(platformGadget, "Standing Platform", gunPlatformSprite, gunPlatformSprite, 0.5f, 1, null);
        SetIntField(platformGadget, "maxActivePlatforms", 2);
        SetObjectField(platformGadget, "projectilePrefab", platformPrefab);

        PulseGunGadget pulseGadget = holder.GetComponent<PulseGunGadget>();
        if (pulseGadget == null) pulseGadget = Undo.AddComponent<PulseGunGadget>(holder.gameObject);
        ConfigureGadget(pulseGadget, "Pulse Gun", gunPulseSprite, gunPulseSprite, 4f, 2,
            AssetDatabase.LoadAssetAtPath<AudioClip>(PulseAudioPath));
        SetObjectField(pulseGadget, "rechargingHandSprite", gunPulseRechargingSprite);
        SetFloatField(pulseGadget, "stunDuration", 3f);
        SetObjectField(pulseGadget, "projectilePrefab", pulsePrefab);

        DecoyGadget decoyGadget = holder.GetComponent<DecoyGadget>();
        if (decoyGadget == null) decoyGadget = Undo.AddComponent<DecoyGadget>(holder.gameObject);
        ConfigureGadget(decoyGadget, "Decoy", decoyHandSprite, decoyHandSprite, 6f, 2,
            AssetDatabase.LoadAssetAtPath<AudioClip>(DecoyAudioPath));
        SetIntField(decoyGadget, "maxActiveDecoys", 1);
        SetObjectField(decoyGadget, "decoyPrefab", decoyPrefab);

        ShieldGadget shieldGadget = holder.GetComponent<ShieldGadget>();
        if (shieldGadget == null) shieldGadget = Undo.AddComponent<ShieldGadget>(holder.gameObject);
        ConfigureGadget(shieldGadget, "Energy Shield", shieldIconSprite, null, 1f, 3, null);
        SetObjectField(shieldGadget, "shieldPrefab", shieldPrefab);

        if (gunPlatformSprite != null)
            gunRenderer.sprite = gunPlatformSprite;

        SerializedObject managerSO = new SerializedObject(manager);
        SerializedProperty listProp = managerSO.FindProperty("gadgets");
        listProp.ClearArray();
        Gadget[] ordered = { platformGadget, pulseGadget, decoyGadget, shieldGadget };
        for (int i = 0; i < ordered.Length; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
        }

        managerSO.FindProperty("aimPivot").objectReferenceValue = gunPivot;
        managerSO.FindProperty("gunRenderer").objectReferenceValue = gunRenderer;
        managerSO.FindProperty("muzzle").objectReferenceValue = muzzle;

        GameHUD hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
        if (hud != null)
            managerSO.FindProperty("hud").objectReferenceValue = hud;

        managerSO.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        return true;
    }

    private static void ConfigureGadget(
        Gadget gadget,
        string displayName,
        Sprite icon,
        Sprite handSprite,
        float cooldown,
        int energyCost,
        AudioClip fireClip)
    {
        SerializedObject so = new SerializedObject(gadget);
        so.FindProperty("gadgetName").stringValue = displayName;
        so.FindProperty("icon").objectReferenceValue = icon;
        so.FindProperty("handSprite").objectReferenceValue = handSprite;
        so.FindProperty("cooldown").floatValue = cooldown;
        so.FindProperty("energyCost").intValue = energyCost;
        if (fireClip != null) so.FindProperty("fireSound").objectReferenceValue = fireClip;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(gadget);
    }

    private static void SetObjectField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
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

    private static void SetIntField(UnityEngine.Object target, string fieldName, int value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.intValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }

    private static void SetFloatField(UnityEngine.Object target, string fieldName, float value)
    {
        if (target == null) return;
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.floatValue = value;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }
    }

    private static void SetSpriteArray(SerializedProperty arrayProp, Sprite[] sprites)
    {
        if (arrayProp == null || sprites == null) return;
        arrayProp.ClearArray();
        for (int i = 0; i < sprites.Length; i++)
        {
            arrayProp.InsertArrayElementAtIndex(i);
            arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (direct != null) return direct;

        Sprite[] sorted = LoadSortedSprites(assetPath);
        return sorted.Length > 0 ? sorted[0] : null;
    }

    private static Sprite[] LoadSortedSprites(string assetPath)
    {
        UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        List<Sprite> sprites = new List<Sprite>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is Sprite s) sprites.Add(s);
        }
        sprites.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));
        return sprites.ToArray();
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;
        int lastSlash = folderPath.LastIndexOf('/');
        AssetDatabase.CreateFolder(folderPath.Substring(0, lastSlash), folderPath.Substring(lastSlash + 1));
    }
}
#endif
