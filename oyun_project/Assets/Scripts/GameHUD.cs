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
    [SerializeField, Min(120f)] private float minInventionCardWidth = 260f;
    [SerializeField, Min(8f)] private float inventionCardRightPadding = 24f;

    [Header("Researcher Thoughts")]
    [SerializeField] private GameObject thoughtPanel;
    [SerializeField] private TMP_Text thoughtText;
    [TextArea(2, 4)]
    [SerializeField] private string defaultThought = "The doors are locked... X-Prime is watching me. I need to find another way.";
    [SerializeField] private float autoHideSeconds = 6f;

    [Header("Energy / Stamina Bar (Optional - Auto-Built)")]
    [SerializeField] private UnityEngine.UI.Image energyFillImage;
    [SerializeField] private TMP_Text energyLabelText;

    private string currentZoneThought = "";
    private float hideTimer;
    private GameObject controlsOverlay;
    private RectTransform inventionCardRect;
    private TMP_Text inventionHeaderText;

    private void Awake()
    {
        ClearActiveInvention();
        HideThought();
        EnsureEnergyBar();
        RefreshControlsOverlay();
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

        FitInventionCardToText();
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

        FitInventionCardToText();
    }

    private void FitInventionCardToText()
    {
        if (inventionNameText == null) return;

        if (inventionCardRect == null)
            inventionCardRect = inventionNameText.transform.parent as RectTransform;
        if (inventionCardRect == null) return;

        if (inventionHeaderText == null)
        {
            TMP_Text[] texts = inventionCardRect.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i] != inventionNameText)
                {
                    inventionHeaderText = texts[i];
                    break;
                }
            }
        }

        inventionNameText.textWrappingMode = TextWrappingModes.NoWrap;
        float nameWidth = inventionNameText.GetPreferredValues(inventionNameText.text).x;

        float headerWidth = 0f;
        if (inventionHeaderText != null)
        {
            inventionHeaderText.textWrappingMode = TextWrappingModes.NoWrap;
            headerWidth = inventionHeaderText.GetPreferredValues(inventionHeaderText.text).x;
        }

        float leftInset = inventionNameText.rectTransform.offsetMin.x;
        if (leftInset <= 0f) leftInset = 98f;

        float targetWidth = Mathf.Max(
            minInventionCardWidth,
            Mathf.Ceil(leftInset + Mathf.Max(nameWidth, headerWidth) + inventionCardRightPadding));
        inventionCardRect.sizeDelta = new Vector2(targetWidth, inventionCardRect.sizeDelta.y);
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

    public void SetEnergy(int current, int max)
    {
        EnsureEnergyBar();

        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (energyFillImage != null)
        {
            energyFillImage.rectTransform.anchorMax = new Vector2(ratio, 1f);
            if (current <= 0)
                energyFillImage.color = new Color(0.95f, 0.24f, 0.20f, 1f);
            else if (ratio <= 0.35f)
                energyFillImage.color = new Color(0.95f, 0.52f, 0.18f, 1f);
            else
                energyFillImage.color = new Color(0.22f, 0.88f, 0.96f, 1f);
        }

        if (energyLabelText != null)
            energyLabelText.text = $"ENERGY  {current} / {max}";
    }

    private void EnsureEnergyBar()
    {
        if (energyFillImage != null && energyLabelText != null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = GetComponentInChildren<Canvas>();
        if (canvas == null) return;

        GameObject root = new GameObject("EnergyBarPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        root.transform.SetParent(canvas.transform, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(0f, 1f);
        rootRect.pivot = new Vector2(0f, 1f);
        rootRect.anchoredPosition = new Vector2(36f, -158f);
        rootRect.sizeDelta = new Vector2(260f, 38f);

        UnityEngine.UI.Image bg = root.GetComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0.05f, 0.08f, 0.13f, 0.90f);

        GameObject trackObj = new GameObject("Track", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        trackObj.transform.SetParent(root.transform, false);
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.offsetMin = new Vector2(10f, 6f);
        trackRect.offsetMax = new Vector2(-10f, 16f);
        trackObj.GetComponent<UnityEngine.UI.Image>().color = new Color(0.11f, 0.17f, 0.24f, 1f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fillObj.transform.SetParent(trackObj.transform, false);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        energyFillImage = fillObj.GetComponent<UnityEngine.UI.Image>();
        energyFillImage.color = new Color(0.22f, 0.88f, 0.96f, 1f);

        GameObject labelObj = new GameObject("EnergyLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(root.transform, false);
        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.45f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(10f, 0f);
        labelRect.offsetMax = new Vector2(-10f, -2f);

        energyLabelText = labelObj.GetComponent<TextMeshProUGUI>();
        if (inventionNameText != null && inventionNameText.font != null)
            energyLabelText.font = inventionNameText.font;
        energyLabelText.fontSize = 15f;
        energyLabelText.fontStyle = FontStyles.Bold;
        energyLabelText.alignment = TextAlignmentOptions.MidlineLeft;
        energyLabelText.color = new Color(0.82f, 0.96f, 1f, 1f);
        energyLabelText.text = "ENERGY  10 / 10";
    }

    public void RefreshControlsOverlay()
    {
        bool show = SettingsUI.ShowControlsHUD;
        if (!show)
        {
            if (controlsOverlay != null) controlsOverlay.SetActive(false);
            return;
        }

        if (controlsOverlay == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = GetComponentInChildren<Canvas>();
            if (canvas == null) return;

            controlsOverlay = new GameObject("ControlsHudOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            controlsOverlay.transform.SetParent(canvas.transform, false);

            RectTransform rt = controlsOverlay.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(24f, 20f);
            rt.sizeDelta = new Vector2(820f, 34f);
            controlsOverlay.GetComponent<UnityEngine.UI.Image>().color = new Color(0.05f, 0.08f, 0.13f, 0.78f);

            GameObject txtObj = new GameObject("ControlsText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(controlsOverlay.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 2f);
            trt.offsetMax = new Vector2(-12f, -2f);

            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            if (inventionNameText != null && inventionNameText.font != null)
                tmp.font = inventionNameText.font;
            tmp.fontSize = 14f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = new Color(0.82f, 0.94f, 1f, 0.95f);
            tmp.raycastTarget = false;
            tmp.text = "[A/D] Move   |   [Space] Jump   |   [LMB] Gadget   |   [1-4 / Scroll] Switch   |   [E] Interact   |   [R] Hint   |   [Esc] Pause";
        }

        controlsOverlay.SetActive(true);
    }
}
