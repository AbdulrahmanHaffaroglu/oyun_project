using TMPro;
using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string firstLevelScene = "Level1";

    [Header("UI References")]
    [SerializeField] private UnityEngine.UI.Button newGameButton;
    [SerializeField] private UnityEngine.UI.Button continueButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button exitButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;

    private void Awake()
    {
        Time.timeScale = 1f;
        SettingsUI.ApplyAudioSettings();

        if (newGameButton != null)
            newGameButton.onClick.AddListener(OnNewGameClicked);

        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueClicked);

        EnsureSettingsButton();
        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettingsClicked);

        if (exitButton != null)
            exitButton.onClick.AddListener(OnExitClicked);
    }

    private void Start()
    {
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        bool hasSave = SaveSystem.HasSave();

        if (continueButton != null)
        {
            continueButton.interactable = hasSave;

            TMP_Text label = continueButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = hasSave ? new Color(0.95f, 0.97f, 1f, 1f) : new Color(0.55f, 0.62f, 0.70f, 0.55f);

            UnityEngine.UI.Image bg = continueButton.GetComponent<UnityEngine.UI.Image>();
            if (bg != null)
                bg.color = hasSave ? Color.white : new Color(0.75f, 0.75f, 0.75f, 0.45f);
        }

        if (statusText != null)
        {
            statusText.text = hasSave
                ? $"LAST CHECKPOINT: {SaveSystem.GetSavedScene(firstLevelScene).ToUpper()}"
                : "NO SAVED SESSION";
        }
    }

    public void OnNewGameClicked()
    {
        if (CutscenePlayer.IsPlaying) return;

        PlayClickSound();
        SaveSystem.ClearSave();
        SaveSystem.SaveProgress(firstLevelScene);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        CutscenePlayer.PlayOpening(canvas, () => SaveSystem.LoadScene(firstLevelScene), PlayClickSound);
    }

    public void OnContinueClicked()
    {
        if (!SaveSystem.HasSave()) return;

        PlayClickSound();
        string targetScene = SaveSystem.GetSavedScene(firstLevelScene);
        SaveSystem.LoadScene(targetScene);
    }

    public void OnSettingsClicked()
    {
        PlayClickSound();
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        SettingsUI.Open(canvas, null, PlayClickSound);
    }

    public void OnExitClicked()
    {
        PlayClickSound();
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void EnsureSettingsButton()
    {
        if (settingsButton != null || newGameButton == null) return;

        Transform group = newGameButton.transform.parent;
        if (group == null) return;

        settingsButton = Instantiate(newGameButton, group);
        settingsButton.name = "SettingsButton";
        settingsButton.onClick.RemoveAllListeners();

        TMP_Text label = settingsButton.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "SETTINGS";

        if (exitButton != null && exitButton.transform.parent == group)
            settingsButton.transform.SetSiblingIndex(exitButton.transform.GetSiblingIndex());

        // Size buttons neatly so all 4 fit cleanly between Title and StatusText
        RectTransform groupRt = group as RectTransform;
        if (groupRt != null)
            groupRt.sizeDelta = new Vector2(groupRt.sizeDelta.x, 310f);

        UnityEngine.UI.VerticalLayoutGroup vlg = group.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        if (vlg != null) vlg.spacing = 14f;

        for (int i = 0; i < group.childCount; i++)
        {
            RectTransform childRt = group.GetChild(i) as RectTransform;
            if (childRt != null)
                childRt.sizeDelta = new Vector2(childRt.sizeDelta.x, 64f);
        }
    }

    private void PlayClickSound()
    {
        if (sfxSource != null && clickClip != null)
            sfxSource.PlayOneShot(clickClip);
    }
}
