using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LevelDoor : MonoBehaviour
{
    [Tooltip("Exact name of the scene to load (e.g. Level2).")]
    public string nextSceneName = "Level2";

    [Tooltip("If checked, the player must press E while standing at the door. If unchecked, touching the door loads immediately.")]
    public bool requireKeyPress = false;

    private bool playerAtDoor;
    private bool hasTriggered;

    private void Update()
    {
        if (!requireKeyPress || !playerAtDoor || hasTriggered) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
        {
            LoadNextLevel();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleEnter(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other)) playerAtDoor = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleEnter(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (IsPlayer(collision.collider)) playerAtDoor = false;
    }

    private void HandleEnter(Collider2D other)
    {
        if (hasTriggered || !IsPlayer(other)) return;

        playerAtDoor = true;
        if (!requireKeyPress)
        {
            LoadNextLevel();
        }
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
    }

    private void LoadNextLevel()
    {
        if (hasTriggered || string.IsNullOrEmpty(nextSceneName)) return;
        hasTriggered = true;

        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
            return;
        }

#if UNITY_EDITOR
        string scenePath = $"Assets/Scenes/{nextSceneName}.unity";
        if (System.IO.File.Exists(scenePath))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
            return;
        }
#endif

        Debug.LogError($"Scene '{nextSceneName}' could not be loaded. Add it in File > Build Profiles > Scene List.");
        hasTriggered = false;
    }
}
