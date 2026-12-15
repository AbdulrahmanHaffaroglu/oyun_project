using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveSystem
{
    private const string SceneKey = "XPrime_LastScene";
    private const string DoorKey = "XPrime_LastDoor";
    private const string CheckpointSceneKey = "XPrime_CheckpointScene";
    private const string CheckpointXKey = "XPrime_CheckpointX";
    private const string CheckpointYKey = "XPrime_CheckpointY";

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

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(CheckpointSceneKey);
        PlayerPrefs.DeleteKey(CheckpointXKey);
        PlayerPrefs.DeleteKey(CheckpointYKey);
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
        PlayerPrefs.DeleteKey(SceneKey);
        PlayerPrefs.DeleteKey(DoorKey);
        ClearCheckpoint();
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
