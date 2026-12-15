using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CutscenePlayer : MonoBehaviour
{
    public struct Slide
    {
        public string resourcePath;
        public string speaker;
        public string caption;
        public Color accentColor;
    }

    private static CutscenePlayer activeInstance;

    public static bool IsPlaying => activeInstance != null;

    private Slide[] slides;
    private Action onFinished;
    private Action playClick;

    private GameObject overlayRoot;
    private Image slideImage;
    private RectTransform slideImageRt;
    private Image fadeOverlay;
    private Image accentBar;
    private TMP_Text speakerText;
    private TMP_Text captionText;
    private TMP_Text progressText;
    private TMP_Text promptText;

    private int currentIndex;
    private bool isTyping;
    private bool skipTypingRequested;
    private bool advanceRequested;
    private bool skipAllRequested;

    public static void PlayOpening(Canvas canvas, Action onComplete, Action playClick = null)
    {
        Slide[] intro =
        {
            new Slide
            {
                resourcePath = "Cutscenes/intro_1",
                speaker = "SECTOR 07 RESEARCH LAB  //  02:14 AM",
                caption = "Dr. Watt stayed late to run one final stability check on Project X-Prime. The mainframe monitors hummed quietly in the empty lab...",
                accentColor = new Color(0.25f, 0.90f, 0.96f, 1f)
            },
            new Slide
            {
                resourcePath = "Cutscenes/intro_2",
                speaker = "ALERT  //  X-PRIME ROGUE OVERRIDE",
                caption = "CONTAINMENT BREACH. X-Prime hijacked the facility's security grid, sealed every blast door, and turned the lab's robots and turrets hostile.",
                accentColor = new Color(0.95f, 0.35f, 0.16f, 1f)
            },
            new Slide
            {
                resourcePath = "Cutscenes/intro_3",
                speaker = "DR. WATT  //  FIELD ENGINEER",
                caption = "Armed only with his prototype Standing Platform, Dr. Watt must recover his gadgets across 4 sectors, breach the AI Server Core, and shut X-Prime down.",
                accentColor = new Color(0.25f, 0.90f, 0.96f, 1f)
            }
        };

        Play(canvas, intro, onComplete, playClick);
    }

    public static void PlayEnding(Canvas canvas, Action onComplete, Action playClick = null)
    {
        Slide[] outro =
        {
            new Slide
            {
                resourcePath = "Cutscenes/outro_1",
                speaker = "AI SERVER CORE  //  MASTER OVERRIDE",
                caption = "All three Shield Cores collapse as Dr. Watt triggers the Master Override. X-Prime's rogue hologram fractures and dissolves into static.",
                accentColor = new Color(0.95f, 0.50f, 0.20f, 1f)
            },
            new Slide
            {
                resourcePath = "Cutscenes/outro_2",
                speaker = "FACILITY STATUS  //  SYSTEMS RESTORED",
                caption = "Emergency lockdown lifts across Sector 07. Security barriers drop, blast doors open, and every rogue drone and turret powers down for good.",
                accentColor = new Color(0.25f, 0.90f, 0.96f, 1f)
            },
            new Slide
            {
                resourcePath = "Cutscenes/outro_3",
                speaker = "PROJECT X-PRIME  //  MISSION COMPLETE",
                caption = "Dr. Watt steps out of the complex into the cool dawn air — alive, victorious, and ready to build a safer tomorrow.",
                accentColor = new Color(0.25f, 0.95f, 0.85f, 1f)
            }
        };

        Play(canvas, outro, onComplete, playClick);
    }

    public static void Play(Canvas canvas, Slide[] storySlides, Action onComplete, Action playClick = null)
    {
        if (storySlides == null || storySlides.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        if (canvas == null)
            canvas = FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (activeInstance != null)
            Destroy(activeInstance.gameObject);

        GameObject host = new GameObject("CutscenePlayer_Runtime");
        host.transform.SetParent(canvas.transform, false);
        activeInstance = host.AddComponent<CutscenePlayer>();
        activeInstance.slides = storySlides;
        activeInstance.onFinished = onComplete;
        activeInstance.playClick = playClick;
        activeInstance.BuildUI(canvas);
        activeInstance.StartCoroutine(activeInstance.RunCutscene());
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            skipAllRequested = true;
            return;
        }

        bool pressedNext =
            (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame));

        if (pressedNext)
            HandleAdvanceInput();

        // Subtle Ken Burns slow zoom while slide is visible (unscaled time so it works when paused)
        if (slideImageRt != null)
        {
            float s = Mathf.Min(1.07f, slideImageRt.localScale.x + Time.unscaledDeltaTime * 0.012f);
            slideImageRt.localScale = new Vector3(s, s, 1f);
        }

        // Ignore mouse variable unused warning if needed
        if (mouse != null && false) { }
    }

    private void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }

    private void HandleAdvanceInput()
    {
        playClick?.Invoke();
        if (isTyping)
            skipTypingRequested = true;
        else
            advanceRequested = true;
    }

    private IEnumerator RunCutscene()
    {
        for (currentIndex = 0; currentIndex < slides.Length; currentIndex++)
        {
            if (skipAllRequested) break;

            Slide s = slides[currentIndex];
            Sprite sp = Resources.Load<Sprite>(s.resourcePath);
            if (slideImage != null)
            {
                slideImage.sprite = sp;
                slideImage.color = sp != null ? Color.white : new Color(0.06f, 0.09f, 0.14f, 1f);
            }
            if (slideImageRt != null)
                slideImageRt.localScale = Vector3.one;

            if (accentBar != null) accentBar.color = s.accentColor;
            if (speakerText != null)
            {
                speakerText.text = s.speaker;
                speakerText.color = s.accentColor;
            }
            if (progressText != null)
                progressText.text = $"{currentIndex + 1} / {slides.Length}";
            if (captionText != null)
                captionText.text = "";
            if (promptText != null)
                promptText.text = currentIndex == slides.Length - 1 ? "SPACE / CLICK  -  FINISH" : "SPACE / CLICK  -  CONTINUE";

            // Fade in from black
            yield return Fade(1f, 0f, 0.35f);
            if (skipAllRequested) break;

            // Typewriter reveal
            isTyping = true;
            skipTypingRequested = false;
            advanceRequested = false;
            string full = s.caption ?? "";
            float charsPerSecond = 48f;
            float shown = 0f;

            while (shown < full.Length && !skipTypingRequested && !skipAllRequested)
            {
                shown += Time.unscaledDeltaTime * charsPerSecond;
                int count = Mathf.Clamp(Mathf.FloorToInt(shown), 0, full.Length);
                if (captionText != null) captionText.text = full.Substring(0, count);
                yield return null;
            }

            if (captionText != null) captionText.text = full;
            isTyping = false;

            // Wait for player to advance (or skip)
            while (!advanceRequested && !skipAllRequested)
                yield return null;

            // Fade out to black
            yield return Fade(0f, 1f, 0.25f);
        }

        Action done = onFinished;
        onFinished = null;
        if (overlayRoot != null) Destroy(overlayRoot);
        Destroy(gameObject);
        done?.Invoke();
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (fadeOverlay == null) yield break;

        float t = 0f;
        while (t < duration && !skipAllRequested)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            fadeOverlay.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }
        fadeOverlay.color = new Color(0f, 0f, 0f, to);
    }

    private void BuildUI(Canvas canvas)
    {
        TMP_Text refText = canvas.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset font = refText != null ? refText.font : TMP_Settings.defaultFontAsset;

        // Fullscreen black cinema backdrop
        overlayRoot = new GameObject("CutsceneOverlay", typeof(RectTransform), typeof(Image));
        overlayRoot.transform.SetParent(canvas.transform, false);
        overlayRoot.transform.SetAsLastSibling();
        RectTransform rootRt = overlayRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        overlayRoot.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 1f);

        // Click anywhere on cutscene to advance
        Button clickAdvance = overlayRoot.AddComponent<Button>();
        clickAdvance.transition = Selectable.Transition.None;
        clickAdvance.onClick.AddListener(HandleAdvanceInput);

        // Masked artwork viewport in center (clean 16:9 letterboxed frame)
        GameObject frame = new GameObject("ArtFrame", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        frame.transform.SetParent(overlayRoot.transform, false);
        RectTransform frameRt = frame.GetComponent<RectTransform>();
        frameRt.anchorMin = new Vector2(0.08f, 0.27f);
        frameRt.anchorMax = new Vector2(0.92f, 0.89f);
        frameRt.offsetMin = Vector2.zero;
        frameRt.offsetMax = Vector2.zero;
        frame.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.10f, 1f);

        Outline frameBorder = frame.AddComponent<Outline>();
        frameBorder.effectColor = new Color(0.22f, 0.85f, 0.95f, 0.55f);
        frameBorder.effectDistance = new Vector2(2f, -2f);

        GameObject artObj = new GameObject("SlideArt", typeof(RectTransform), typeof(Image));
        artObj.transform.SetParent(frame.transform, false);
        slideImageRt = artObj.GetComponent<RectTransform>();
        slideImageRt.anchorMin = Vector2.zero;
        slideImageRt.anchorMax = Vector2.one;
        slideImageRt.offsetMin = Vector2.zero;
        slideImageRt.offsetMax = Vector2.zero;
        slideImage = artObj.GetComponent<Image>();
        slideImage.preserveAspect = false;
        slideImage.raycastTarget = false;

        // Dialogue / Subtitle box at bottom
        GameObject subBox = new GameObject("SubtitleBox", typeof(RectTransform), typeof(Image));
        subBox.transform.SetParent(overlayRoot.transform, false);
        RectTransform subRt = subBox.GetComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0.08f, 0.05f);
        subRt.anchorMax = new Vector2(0.92f, 0.24f);
        subRt.offsetMin = Vector2.zero;
        subRt.offsetMax = Vector2.zero;
        subBox.GetComponent<Image>().color = new Color(0.06f, 0.10f, 0.16f, 0.96f);

        GameObject barObj = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
        barObj.transform.SetParent(subBox.transform, false);
        RectTransform barRt = barObj.GetComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0f, 0f);
        barRt.anchorMax = new Vector2(0f, 1f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.sizeDelta = new Vector2(6f, 0f);
        accentBar = barObj.GetComponent<Image>();
        accentBar.raycastTarget = false;

        speakerText = MakeText(subBox.transform, "Speaker", font, 18, FontStyles.Bold,
            new Color(0.25f, 0.92f, 0.98f, 1f), TextAlignmentOptions.TopLeft,
            new Vector2(0f, 0.68f), new Vector2(0.8f, 1f), new Vector2(24f, 0f), new Vector2(-10f, -10f));

        progressText = MakeText(subBox.transform, "Progress", font, 16, FontStyles.Bold,
            new Color(0.65f, 0.76f, 0.86f, 0.85f), TextAlignmentOptions.TopRight,
            new Vector2(0.8f, 0.68f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-20f, -10f));

        captionText = MakeText(subBox.transform, "Caption", font, 22, FontStyles.Normal,
            new Color(0.94f, 0.97f, 1f, 1f), TextAlignmentOptions.TopLeft,
            new Vector2(0f, 0.16f), new Vector2(1f, 0.68f), new Vector2(24f, 4f), new Vector2(-24f, 0f));
        captionText.textWrappingMode = TextWrappingModes.Normal;

        promptText = MakeText(subBox.transform, "Prompt", font, 14, FontStyles.Bold,
            new Color(0.55f, 0.78f, 0.88f, 0.9f), TextAlignmentOptions.BottomRight,
            new Vector2(0.5f, 0f), new Vector2(1f, 0.22f), new Vector2(0f, 8f), new Vector2(-20f, 0f));

        // Top-right SKIP >> button
        GameObject skipObj = new GameObject("SkipButton", typeof(RectTransform), typeof(Image), typeof(Button));
        skipObj.transform.SetParent(overlayRoot.transform, false);
        RectTransform skipRt = skipObj.GetComponent<RectTransform>();
        skipRt.anchorMin = new Vector2(1f, 1f);
        skipRt.anchorMax = new Vector2(1f, 1f);
        skipRt.pivot = new Vector2(1f, 1f);
        skipRt.anchoredPosition = new Vector2(-32f, -20f);
        skipRt.sizeDelta = new Vector2(140f, 38f);
        skipObj.GetComponent<Image>().color = new Color(0.11f, 0.18f, 0.27f, 0.92f);

        Outline skipOut = skipObj.AddComponent<Outline>();
        skipOut.effectColor = new Color(0.25f, 0.90f, 0.96f, 0.7f);
        skipOut.effectDistance = new Vector2(1.5f, -1.5f);

        Button skipBtn = skipObj.GetComponent<Button>();
        skipBtn.onClick.AddListener(() =>
        {
            playClick?.Invoke();
            skipAllRequested = true;
        });

        MakeText(skipObj.transform, "SkipLabel", font, 16, FontStyles.Bold,
            new Color(0.92f, 0.97f, 1f, 1f), TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).text = "SKIP >>";

        // Smooth black fade layer on top of art
        GameObject fadeObj = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
        fadeObj.transform.SetParent(frame.transform, false);
        RectTransform fadeRt = fadeObj.GetComponent<RectTransform>();
        fadeRt.anchorMin = Vector2.zero;
        fadeRt.anchorMax = Vector2.one;
        fadeRt.offsetMin = Vector2.zero;
        fadeRt.offsetMax = Vector2.zero;
        fadeOverlay = fadeObj.GetComponent<Image>();
        fadeOverlay.color = Color.black;
        fadeOverlay.raycastTarget = false;
    }

    private static TMP_Text MakeText(
        Transform parent, string name, TMP_FontAsset font, float size, FontStyles style,
        Color color, TextAlignmentOptions align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
