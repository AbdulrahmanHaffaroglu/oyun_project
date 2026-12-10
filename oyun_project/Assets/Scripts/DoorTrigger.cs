using UnityEngine;
using UnityEngine.InputSystem;

public class DoorTrigger : MonoBehaviour
{
    [Header("Destination")]
    [SerializeField] private string nextSceneName = "Level2";
    [SerializeField] private string doorId = "";
    [SerializeField] private bool requireKeyPress = true;
    [SerializeField] private bool isLocked = false;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private GameObject promptObject;
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Color lockedColor = new Color(0.95f, 0.35f, 0.2f, 1f);
    [SerializeField] private Color unlockedColor = new Color(0.25f, 0.88f, 0.95f, 1f);
    [SerializeField] private AudioClip openSound;

    private bool playerInRange;
    private bool hasTriggered;

    private void Start()
    {
        UpdateVisuals();
        if (promptObject != null) promptObject.SetActive(false);
    }

    private void Update()
    {
        if (!requireKeyPress || !playerInRange || isLocked || hasTriggered) return;
        if (PauseAndRestartUI.IsMenuOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
        {
            EnterDoor();
        }
    }

    public void Unlock()
    {
        SetLocked(false);
    }

    public void SetLocked(bool locked)
    {
        isLocked = locked;
        UpdateVisuals();
        if (promptObject != null)
            promptObject.SetActive(playerInRange && !isLocked);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || !IsPlayer(other)) return;

        playerInRange = true;
        if (promptObject != null)
            promptObject.SetActive(!isLocked);

        if (!requireKeyPress && !isLocked)
            EnterDoor();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        playerInRange = false;
        if (promptObject != null)
            promptObject.SetActive(false);
    }

    private void EnterDoor()
    {
        if (hasTriggered || isLocked || string.IsNullOrEmpty(nextSceneName)) return;
        hasTriggered = true;

        if (openSound != null)
            AudioSource.PlayClipAtPoint(openSound, transform.position);

        SaveSystem.SaveProgress(nextSceneName, doorId);
        SaveSystem.LoadScene(nextSceneName);
    }

    private void UpdateVisuals()
    {
        if (doorRenderer != null)
            doorRenderer.color = isLocked ? lockedColor : unlockedColor;
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
    }
}
