using UnityEngine;
using UnityEngine.SceneManagement;

public class Spike : MonoBehaviour
{
    private bool hasKilled;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKill(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryKill(collision.collider);
    }

    private void TryKill(Collider2D other)
    {
        if (hasKilled) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

        hasKilled = true;
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
#if UNITY_EDITOR
        else
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                activeScene.path,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
        }
#endif
    }
}
