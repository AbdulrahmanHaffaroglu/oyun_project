using UnityEngine;
using UnityEngine.InputSystem;

public class MasterOverrideTerminal : MonoBehaviour
{
    [Header("Boss & Win Screen")]
    [SerializeField] private XPrimeBossController bossController;
    [SerializeField] private GameObject winScreenPanel;
    [SerializeField] private bool requireKeyPress = true;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer indicatorRenderer;
    [SerializeField] private Color lockedColor = new Color(1f, 0.35f, 0.18f, 1f);
    [SerializeField] private Color unlockedColor = new Color(0.22f, 0.92f, 0.96f, 1f);
    [SerializeField] private AudioClip unlockSound;
    [SerializeField] private AudioClip shutdownSound;

    private bool isUnlocked;
    private bool isActivated;
    private bool playerInRange;

    public bool IsUnlocked => isUnlocked;

    private void Start()
    {
        if (winScreenPanel != null)
            winScreenPanel.SetActive(false);

        ApplyVisuals();
    }

    private void Update()
    {
        if (!requireKeyPress || !playerInRange || isActivated || PauseAndRestartUI.IsMenuOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryActivate();
        }
    }

    public void UnlockTerminal()
    {
        if (isUnlocked) return;
        isUnlocked = true;
        ApplyVisuals();

        if (unlockSound != null)
            AudioSource.PlayClipAtPoint(unlockSound, transform.position);
    }

    public void TryActivate()
    {
        if (isActivated) return;

        if (!isUnlocked)
        {
            GameHUD hud = FindFirstObjectByType<GameHUD>();
            if (hud != null)
                hud.ShowThought("Master Override is locked! Overload all 3 Shield Generator Pylons first.");
            return;
        }

        isActivated = true;

        if (bossController != null)
            bossController.ShutdownBoss();

        if (shutdownSound != null)
            AudioSource.PlayClipAtPoint(shutdownSound, transform.position);

        SaveSystem.ClearSave();
        Time.timeScale = 0f;

        Canvas canvas = winScreenPanel != null
            ? winScreenPanel.GetComponentInParent<Canvas>()
            : FindFirstObjectByType<Canvas>();

        CutscenePlayer.PlayEnding(canvas, () =>
        {
            if (winScreenPanel != null)
            {
                winScreenPanel.SetActive(true);
                Time.timeScale = 0f;
            }
        });
    }

    [ContextMenu("Test Unlock Terminal")]
    public void TestUnlock()
    {
        UnlockTerminal();
    }

    [ContextMenu("Test Trigger Win")]
    public void TestTriggerWin()
    {
        UnlockTerminal();
        TryActivate();
    }

    private void ApplyVisuals()
    {
        if (indicatorRenderer != null)
            indicatorRenderer.color = isUnlocked ? unlockedColor : lockedColor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isActivated || !IsPlayer(other)) return;

        playerInRange = true;
        if (!requireKeyPress)
            TryActivate();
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
