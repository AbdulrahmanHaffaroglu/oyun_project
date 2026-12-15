using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    private const string VolumeKey = "XPrime_MasterVolume";
    private const string MutedKey = "XPrime_Muted";
    private const string ShowControlsKey = "XPrime_ShowControls";

    private static SettingsUI activeInstance;
    private static AudioSource sharedSfxSource;

    private GameObject modalRoot;
    private Slider volumeSlider;
    private TMP_Text volumeValueText;
    private TMP_Text muteButtonText;
    private Image muteButtonBg;
    private TMP_Text controlsToggleText;
    private Image controlsToggleBg;
    private Action onCloseCallback;
    private Action playClickCallback;
    private static int closedOnFrame = -1;

    public static bool IsOpen => activeInstance != null && activeInstance.modalRoot != null && activeInstance.modalRoot.activeSelf;
    public static bool WasClosedThisFrame => closedOnFrame == Time.frameCount;

    public static float MasterVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }
    }

    public static bool IsMuted
    {
        get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
            PlayerPrefs.Save();
            ApplyAudioSettings();
        }
    }

    public static float EffectiveVolume => IsMuted ? 0f : MasterVolume * MasterVolume;

    public static bool ShowControlsHUD
    {
        get => PlayerPrefs.GetInt(ShowControlsKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(ShowControlsKey, value ? 1 : 0);
            PlayerPrefs.Save();
            NotifyHUD();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitOnLoad()
    {
        sharedSfxSource = null;
        closedOnFrame = -1;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyAudioSettings();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyAudioSettings();
    }

    public static void ApplyAudioSettings()
    {
        AudioListener.volume = EffectiveVolume;

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null)
                sources[i].ignoreListenerVolume = false;
        }
    }

    public static void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;

        float effective = EffectiveVolume;
        AudioListener.volume = effective;
        if (effective <= 0.0001f) return;

        AudioSource src = EnsureSfxSource();
        src.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static AudioSource EnsureSfxSource()
    {
        if (sharedSfxSource == null)
        {
            GameObject go = new GameObject("XPrime_MasterSFX");
            DontDestroyOnLoad(go);
            sharedSfxSource = go.AddComponent<AudioSource>();
            sharedSfxSource.playOnAwake = false;
            sharedSfxSource.spatialBlend = 0f;
            sharedSfxSource.volume = 1f;
            sharedSfxSource.ignoreListenerVolume = false;
            sharedSfxSource.ignoreListenerPause = false;
        }
        return sharedSfxSource;
    }

    public static void Open(Canvas parentCanvas, Action onClose = null, Action playClick = null)
    {
        if (parentCanvas == null) return;

        if (activeInstance == null || activeInstance.modalRoot == null)
        {
            GameObject host = new GameObject("SettingsUI_Runtime");
            host.transform.SetParent(parentCanvas.transform, false);
            activeInstance = host.AddComponent<SettingsUI>();
            activeInstance.BuildModal(parentCanvas);
        }

        activeInstance.onCloseCallback = onClose;
        activeInstance.playClickCallback = playClick;
        activeInstance.RefreshVisuals();
        activeInstance.modalRoot.transform.SetAsLastSibling();
        activeInstance.modalRoot.SetActive(true);
    }

    public static void Close()
    {
        if (activeInstance == null || activeInstance.modalRoot == null || !activeInstance.modalRoot.activeSelf)
            return;

        activeInstance.playClickCallback?.Invoke();
        activeInstance.modalRoot.SetActive(false);
        closedOnFrame = Time.frameCount;

        Action cb = activeInstance.onCloseCallback;
        activeInstance.onCloseCallback = null;
        cb?.Invoke();
    }

    private void Update()
    {
        if (modalRoot == null || !modalRoot.activeSelf) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }

    private void BuildModal(Canvas canvas)
    {
        TMP_Text refText = canvas.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = refText != null ? refText.font : TMP_Settings.defaultFontAsset;

        // Dimmed backdrop
        modalRoot = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(Image));
        modalRoot.transform.SetParent(canvas.transform, false);
        RectTransform overlayRt = modalRoot.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        modalRoot.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.82f);

        // Main dark sci-fi card
        GameObject card = CreatePanel(modalRoot.transform, "SettingsCard", new Vector2(740f, 640f), new Color(0.07f, 0.11f, 0.17f, 0.98f));
        Outline border = card.AddComponent<Outline>();
        border.effectColor = new Color(0.22f, 0.85f, 0.95f, 0.85f);
        border.effectDistance = new Vector2(2f, -2f);

        // Top cyan accent strip
        GameObject accent = CreatePanel(card.transform, "TopAccent", new Vector2(740f, 5f), new Color(0.22f, 0.88f, 0.96f, 1f));
        RectTransform accentRt = accent.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0.5f, 1f);
        accentRt.anchorMax = new Vector2(0.5f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.anchoredPosition = Vector2.zero;

        // Title
        CreateLabel(card.transform, "Title", "SETTINGS", font, 34, FontStyles.Bold,
            new Color(0.25f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Center, new Vector2(0f, 272f), new Vector2(660f, 44f));

        // ------------------------------------------------------------------
        // SECTION 1: SOUND SETTINGS
        // ------------------------------------------------------------------
        CreateLabel(card.transform, "SoundHeader", "SOUND SETTINGS", font, 18, FontStyles.Bold,
            new Color(0.95f, 0.52f, 0.22f, 1f), TextAlignmentOptions.Left, new Vector2(0f, 220f), new Vector2(650f, 26f));

        CreateLabel(card.transform, "VolLabel", "MASTER VOLUME", font, 18, FontStyles.Normal,
            new Color(0.90f, 0.95f, 1f, 1f), TextAlignmentOptions.Left, new Vector2(-195f, 180f), new Vector2(260f, 30f));

        volumeValueText = CreateLabel(card.transform, "VolValue", "100%", font, 18, FontStyles.Bold,
            new Color(0.25f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Right, new Vector2(275f, 180f), new Vector2(100f, 30f));

        volumeSlider = CreateSlider(card.transform, new Vector2(40f, 180f), new Vector2(330f, 28f));
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        // Mute Audio toggle button
        Button muteBtn = CreateButton(card.transform, "MuteButton", "MUTE AUDIO: OFF", font, 18,
            new Vector2(-165f, 130f), new Vector2(315f, 44f), out muteButtonText, out muteButtonBg);
        muteBtn.onClick.AddListener(OnMuteClicked);

        // Show Controls HUD toggle button
        Button ctrlToggleBtn = CreateButton(card.transform, "ControlsHudToggle", "SHOW CONTROLS HUD: OFF", font, 17,
            new Vector2(165f, 130f), new Vector2(315f, 44f), out controlsToggleText, out controlsToggleBg);
        ctrlToggleBtn.onClick.AddListener(OnControlsToggleClicked);

        // Divider
        GameObject div = CreatePanel(card.transform, "Divider", new Vector2(650f, 2f), new Color(0.22f, 0.85f, 0.95f, 0.35f));
        div.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 88f);

        // ------------------------------------------------------------------
        // SECTION 2: CONTROLS REFERENCE
        // ------------------------------------------------------------------
        CreateLabel(card.transform, "ControlsHeader", "CONTROLS", font, 18, FontStyles.Bold,
            new Color(0.95f, 0.52f, 0.22f, 1f), TextAlignmentOptions.Left, new Vector2(0f, 58f), new Vector2(650f, 26f));

        string[,] rows =
        {
            { "A / D  or  Left / Right", "Move Researcher" },
            { "Space  /  W",             "Jump" },
            { "Left Click",              "Use Active Gadget" },
            { "1 / 2 / 3 / 4  /  Scroll","Switch Gadget (Platform, Pulse, Decoy, Shield)" },
            { "E",                       "Interact (Switches, Doors, Terminals)" },
            { "R",                       "Toggle Researcher Thoughts Hint" },
            { "Esc",                     "Pause / Close Menu" },
            { "Shift + R  /  Shift + L", "Restart Room / Restart Level" }
        };

        float startY = 22f;
        float rowStep = 34f;
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            float y = startY - i * rowStep;
            Color rowBgColor = i % 2 == 0
                ? new Color(0.11f, 0.16f, 0.24f, 0.65f)
                : new Color(0.09f, 0.13f, 0.20f, 0.35f);
            GameObject rowBg = CreatePanel(card.transform, $"CtrlRow_{i}", new Vector2(650f, 30f), rowBgColor);
            rowBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, y);

            CreateLabel(rowBg.transform, "Key", rows[i, 0], font, 16, FontStyles.Bold,
                new Color(0.25f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Left, new Vector2(-185f, 0f), new Vector2(250f, 26f));

            CreateLabel(rowBg.transform, "Action", rows[i, 1], font, 16, FontStyles.Normal,
                new Color(0.90f, 0.94f, 0.98f, 1f), TextAlignmentOptions.Left, new Vector2(120f, 0f), new Vector2(380f, 26f));
        }

        // Close button
        Button closeBtn = CreateButton(card.transform, "CloseSettingsButton", "BACK", font, 22,
            new Vector2(0f, -270f), new Vector2(240f, 50f), out _, out Image closeBg);
        closeBg.color = new Color(0.14f, 0.42f, 0.52f, 1f);
        closeBtn.onClick.AddListener(Close);

        modalRoot.SetActive(false);
    }

    private void OnVolumeChanged(float value)
    {
        MasterVolume = value;
        if (value > 0.01f && IsMuted)
            IsMuted = false;

        RefreshVisuals();
    }

    private void OnMuteClicked()
    {
        IsMuted = !IsMuted;
        playClickCallback?.Invoke();
        RefreshVisuals();
    }

    private void OnControlsToggleClicked()
    {
        playClickCallback?.Invoke();
        ShowControlsHUD = !ShowControlsHUD;
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        float vol = MasterVolume;
        bool muted = IsMuted;
        bool showHud = ShowControlsHUD;

        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(vol);

        if (volumeValueText != null)
            volumeValueText.text = muted ? "MUTED" : $"{Mathf.RoundToInt(vol * 100f)}%";

        if (muteButtonText != null)
            muteButtonText.text = muted ? "MUTE AUDIO: ON" : "MUTE AUDIO: OFF";
        if (muteButtonBg != null)
            muteButtonBg.color = muted
                ? new Color(0.72f, 0.25f, 0.16f, 1f)
                : new Color(0.12f, 0.22f, 0.32f, 1f);

        if (controlsToggleText != null)
            controlsToggleText.text = showHud ? "SHOW CONTROLS HUD: ON" : "SHOW CONTROLS HUD: OFF";
        if (controlsToggleBg != null)
            controlsToggleBg.color = showHud
                ? new Color(0.14f, 0.48f, 0.56f, 1f)
                : new Color(0.12f, 0.22f, 0.32f, 1f);
    }

    private static void NotifyHUD()
    {
        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null)
            hud.RefreshControlsOverlay();
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static TMP_Text CreateLabel(
        Transform parent, string name, string text, TMP_FontAsset font,
        float fontSize, FontStyles style, Color color, TextAlignmentOptions align,
        Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(
        Transform parent, string name, string label, TMP_FontAsset font, float fontSize,
        Vector2 pos, Vector2 size, out TMP_Text textComp, out Image bgImage)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        bgImage = go.GetComponent<Image>();
        bgImage.color = new Color(0.12f, 0.22f, 0.32f, 1f);

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.25f, 0.90f, 0.96f, 0.65f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = bgImage;

        textComp = CreateLabel(go.transform, "Label", label, font, fontSize, FontStyles.Bold,
            new Color(0.95f, 0.98f, 1f, 1f), TextAlignmentOptions.Center, Vector2.zero, size);
        return btn;
    }

    private static Slider CreateSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject root = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchoredPosition = pos;
        rootRt.sizeDelta = size;

        // Track background
        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(root.transform, false);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.3f);
        bgRt.anchorMax = new Vector2(1f, 0.7f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.15f, 0.21f, 0.30f, 1f);

        // Fill area
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0f, 0.3f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.7f);
        fillAreaRt.offsetMin = Vector2.zero;
        fillAreaRt.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = new Color(0.22f, 0.88f, 0.96f, 1f);

        // Handle slide area
        GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        RectTransform handleAreaRt = handleArea.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(10f, 0f);
        handleAreaRt.offsetMax = new Vector2(-10f, 0f);

        GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20f, 26f);
        Image handleImg = handle.GetComponent<Image>();
        handleImg.color = new Color(0.95f, 0.98f, 1f, 1f);

        Slider slider = root.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }
}
