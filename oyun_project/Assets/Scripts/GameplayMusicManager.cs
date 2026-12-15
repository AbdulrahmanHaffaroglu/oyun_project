using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays <c>XPrime_Theme_Silent_Circuits_Action</c> as continuous looping background music across
/// gameplay levels (automatically obeying <see cref="SettingsUI"/> Master Volume & Mute) and stops
/// when returning to MainMenu or non-gameplay screens.
/// </summary>
public static class GameplayMusicManager
{
    private const string ResourcePath = "Audio/XPrime_Theme_Silent_Circuits_Action";
    private const string EditorAssetPath = "Assets/XPrime_Assets/Audio/Music/XPrime_Theme_Silent_Circuits_Action.ogg";
    private const float BaseMusicVolume = 0.28f;

    private static AudioSource musicSource;
    private static AudioClip cachedClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitOnLoad()
    {
        musicSource = null;
        cachedClip = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool isGameplayScene =
            !string.Equals(scene.name, "MainMenu", System.StringComparison.OrdinalIgnoreCase) &&
            Object.FindFirstObjectByType<PlayerMovement>() != null;

        if (!isGameplayScene)
        {
            if (musicSource != null && musicSource.isPlaying)
                musicSource.Stop();
            return;
        }

        if (cachedClip == null)
        {
            cachedClip = Resources.Load<AudioClip>(ResourcePath);
#if UNITY_EDITOR
            if (cachedClip == null)
                cachedClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(EditorAssetPath);
#endif
        }

        if (cachedClip == null) return;

        AudioSource src = EnsureMusicSource();
        SettingsUI.ApplyAudioSettings();

        if (src.clip != cachedClip)
            src.clip = cachedClip;

        if (!src.isPlaying)
            src.Play();
    }

    private static AudioSource EnsureMusicSource()
    {
        if (musicSource == null)
        {
            GameObject go = new GameObject("XPrime_GameplayMusic");
            Object.DontDestroyOnLoad(go);
            musicSource = go.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = BaseMusicVolume;
            musicSource.ignoreListenerVolume = false;
            musicSource.ignoreListenerPause = false;
        }

        return musicSource;
    }
}
