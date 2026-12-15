using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveSystem
{
    private const string SceneKey = "XPrime_LastScene";
    private const string DoorKey = "XPrime_LastDoor";
    private const string CheckpointSceneKey = "XPrime_CheckpointScene";
    private const string CheckpointXKey = "XPrime_CheckpointX";
    private const string CheckpointYKey = "XPrime_CheckpointY";
    private const string LevelFlagsSceneKey = "XPrime_LevelFlagsScene";
    private const string LevelFlagsKey = "XPrime_LevelFlags";

    private static AudioClip cachedLoseClip;
    private static float lastLoseSoundTime = -10f;

    public const float DefaultRespawnShieldDuration = 3f;
    private static bool pendingRespawnShield;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitOnLoad()
    {
        pendingRespawnShield = false;
    }

    public static bool ConsumeRespawnShield()
    {
        if (!pendingRespawnShield) return false;
        pendingRespawnShield = false;
        return true;
    }

    public static void SaveProgress(string sceneName, string doorId = "")
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (PlayerPrefs.GetString(CheckpointSceneKey, string.Empty) != sceneName)
            ClearCheckpoint();

        PlayerPrefs.SetString(SceneKey, sceneName);
        PlayerPrefs.SetString(DoorKey, doorId ?? string.Empty);
        PlayerPrefs.Save();
    }

    public static void SaveCheckpoint(string sceneName, Vector3 position)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        PlayerPrefs.SetString(SceneKey, sceneName);
        PlayerPrefs.SetString(CheckpointSceneKey, sceneName);
        PlayerPrefs.SetFloat(CheckpointXKey, position.x);
        PlayerPrefs.SetFloat(CheckpointYKey, position.y);
        PlayerPrefs.Save();
    }

    public static bool TryGetCheckpoint(string sceneName, out Vector3 position)
    {
        position = Vector3.zero;
        if (string.IsNullOrEmpty(sceneName)) return false;

        if (PlayerPrefs.GetString(CheckpointSceneKey, string.Empty) != sceneName)
            return false;

        if (!PlayerPrefs.HasKey(CheckpointXKey) || !PlayerPrefs.HasKey(CheckpointYKey))
            return false;

        position = new Vector3(PlayerPrefs.GetFloat(CheckpointXKey), PlayerPrefs.GetFloat(CheckpointYKey), 0f);
        return true;
    }

    public static void MarkLevelFlag(string sceneName, string flagId)
    {
        if (string.IsNullOrEmpty(sceneName) || string.IsNullOrEmpty(flagId)) return;

        string currentScene = PlayerPrefs.GetString(LevelFlagsSceneKey, string.Empty);
        string flags = currentScene == sceneName ? PlayerPrefs.GetString(LevelFlagsKey, "|") : "|";
        string token = flagId + "|";

        if (!flags.Contains("|" + token))
        {
            flags += token;
            PlayerPrefs.SetString(LevelFlagsSceneKey, sceneName);
            PlayerPrefs.SetString(LevelFlagsKey, flags);
            PlayerPrefs.Save();
        }
    }

    public static bool HasLevelFlag(string sceneName, string flagId)
    {
        if (string.IsNullOrEmpty(sceneName) || string.IsNullOrEmpty(flagId)) return false;
        if (PlayerPrefs.GetString(LevelFlagsSceneKey, string.Empty) != sceneName) return false;

        string flags = PlayerPrefs.GetString(LevelFlagsKey, string.Empty);
        return flags.Contains("|" + flagId + "|");
    }

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(CheckpointSceneKey);
        PlayerPrefs.DeleteKey(CheckpointXKey);
        PlayerPrefs.DeleteKey(CheckpointYKey);
        PlayerPrefs.DeleteKey(LevelFlagsSceneKey);
        PlayerPrefs.DeleteKey(LevelFlagsKey);
        PlayerPrefs.Save();
    }

    public static bool HasSave()
    {
        return PlayerPrefs.HasKey(SceneKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SceneKey));
    }

    public static string GetSavedScene(string fallbackScene = "Level1")
    {
        string saved = PlayerPrefs.GetString(SceneKey, fallbackScene);
        return string.IsNullOrEmpty(saved) ? fallbackScene : saved;
    }

    public static string GetSavedDoor()
    {
        return PlayerPrefs.GetString(DoorKey, string.Empty);
    }

    public static void ClearSave()
    {
        pendingRespawnShield = false;
        PlayerPrefs.DeleteKey(SceneKey);
        PlayerPrefs.DeleteKey(DoorKey);
        ClearCheckpoint();
    }

    public static void PlayLoseSound(float volume = 0.85f)
    {
        if (Time.unscaledTime - lastLoseSoundTime < 0.2f) return;

        if (cachedLoseClip == null)
        {
            cachedLoseClip = Resources.Load<AudioClip>("Audio/lose");
#if UNITY_EDITOR
            if (cachedLoseClip == null)
                cachedLoseClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/XPrime_Assets/Audio/SFX/lose.wav");
#endif
        }

        if (cachedLoseClip == null) return;

        SettingsUI.PlaySFX(cachedLoseClip, volume);

        lastLoseSoundTime = Time.unscaledTime;
    }

    public static void KillPlayerAndReloadScene(float volume = 0.85f)
    {
        pendingRespawnShield = true;
        PlayLoseSound(volume);
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

#if UNITY_EDITOR
        string scenePath = $"Assets/Scenes/{sceneName}.unity";
        if (System.IO.File.Exists(scenePath))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
            return;
        }
#endif

        Debug.LogError($"Scene '{sceneName}' could not be loaded. Add it to File > Build Profiles > Scene List.");
    }
}
