using UnityEngine;
using UnityEngine.InputSystem;

public class ShutdownTerminal : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private bool requireKeyPress = true;

    [Header("Win Screen")]
    [SerializeField] private GameObject winScreenPanel;
    [SerializeField] private string winSceneName = "";

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private GameObject hologramToDisable;
    [SerializeField] private SpriteRenderer terminalIndicator;
    [SerializeField] private Color activeAiColor = new Color(0.95f, 0.35f, 0.18f, 1f);
    [SerializeField] private Color shutdownSafeColor = new Color(0.25f, 0.88f, 0.95f, 1f);
    [SerializeField] private AudioClip shutdownSound;

    private bool playerInRange;
    private bool isShutdown;

    private void Start()
    {
        if (winScreenPanel != null)
            winScreenPanel.SetActive(false);

        if (terminalIndicator != null)
            terminalIndicator.color = activeAiColor;
    }

    private void Update()
    {
        if (!requireKeyPress || !playerInRange || isShutdown || PauseAndRestartUI.IsMenuOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TriggerShutdown();
        }
    }

    public void TriggerShutdown()
    {
        if (isShutdown) return;
        isShutdown = true;

        if (hologramToDisable != null)
            hologramToDisable.SetActive(false);

        if (terminalIndicator != null)
            terminalIndicator.color = shutdownSafeColor;

        if (shutdownSound != null)
            AudioSource.PlayClipAtPoint(shutdownSound, transform.position);

        if (!string.IsNullOrEmpty(winSceneName))
        {
            SaveSystem.SaveProgress(winSceneName);
            SaveSystem.LoadScene(winSceneName);
            return;
        }

        SaveSystem.ClearSave();

        if (winScreenPanel != null)
        {
            winScreenPanel.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isShutdown || !IsPlayer(other)) return;

        playerInRange = true;
        if (!requireKeyPress)
            TriggerShutdown();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
            playerInRange = false;
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
    }
}
