using UnityEngine;
using UnityEngine.SceneManagement;

public class Spike : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // Restart the current level
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}