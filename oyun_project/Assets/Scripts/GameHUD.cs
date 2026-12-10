using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameHUD : MonoBehaviour
{
    [Header("Active Invention Slot (Placeholder)")]
    [SerializeField] private UnityEngine.UI.Image slotFrameImage;
    [SerializeField] private UnityEngine.UI.Image inventionIconImage;
    [SerializeField] private TMP_Text inventionNameText;
    [SerializeField] private Sprite emptySlotSprite;
    [SerializeField] private Sprite activeSlotSprite;

    [Header("Researcher Thoughts")]
    [SerializeField] private GameObject thoughtPanel;
    [SerializeField] private TMP_Text thoughtText;
    [TextArea(2, 4)]
    [SerializeField] private string defaultThought = "The doors are locked... X-Prime is watching me. I need to find another way.";
    [SerializeField] private float autoHideSeconds = 6f;

    private string currentZoneThought = "";
    private float hideTimer;

    private void Awake()
    {
        ClearActiveInvention();
        HideThought();
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        if (thoughtPanel != null && thoughtPanel.activeSelf && autoHideSeconds > 0f)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
                HideThought();
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool shiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (!shiftHeld && keyboard.rKey.wasPressedThisFrame)
        {
            ToggleThought();
        }
    }

    public void SetActiveInvention(Sprite icon, string inventionName)
    {
        if (inventionIconImage != null)
        {
            inventionIconImage.sprite = icon;
            inventionIconImage.enabled = icon != null;
        }

        if (inventionNameText != null)
            inventionNameText.text = string.IsNullOrEmpty(inventionName) ? "EMPTY SLOT" : inventionName.ToUpper();

        if (slotFrameImage != null && activeSlotSprite != null)
            slotFrameImage.sprite = icon != null ? activeSlotSprite : emptySlotSprite;
    }

    public void ClearActiveInvention()
    {
        if (inventionIconImage != null)
        {
            inventionIconImage.sprite = null;
            inventionIconImage.enabled = false;
        }

        if (inventionNameText != null)
            inventionNameText.text = "EMPTY SLOT";

        if (slotFrameImage != null && emptySlotSprite != null)
            slotFrameImage.sprite = emptySlotSprite;
    }

    public void SetZoneThought(string message)
    {
        currentZoneThought = message ?? "";
    }

    public void ClearZoneThought()
    {
        currentZoneThought = "";
    }

    public void ShowThought(string message)
    {
        if (thoughtPanel == null || thoughtText == null) return;

        string textToShow = string.IsNullOrEmpty(message) ? defaultThought : message;
        thoughtText.text = textToShow;
        thoughtPanel.SetActive(true);
        hideTimer = autoHideSeconds;
    }

    public void HideThought()
    {
        if (thoughtPanel != null)
            thoughtPanel.SetActive(false);

        hideTimer = 0f;
    }

    public void ToggleThought()
    {
        if (thoughtPanel == null) return;

        if (thoughtPanel.activeSelf)
        {
            HideThought();
        }
        else
        {
            string message = string.IsNullOrEmpty(currentZoneThought) ? defaultThought : currentZoneThought;
            ShowThought(message);
        }
    }
}
