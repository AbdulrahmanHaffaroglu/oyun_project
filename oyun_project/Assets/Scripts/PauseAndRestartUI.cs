using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class PauseAndRestartUI : MonoBehaviour
{
    public static bool IsMenuOpen { get; private set; }

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuScene = "MainMenu";
    [Tooltip("Leave empty to restart the active scene. Set to the first scene of a multi-room level if needed.")]
    [SerializeField] private string levelStartScene = "";

    [Header("Pause Menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button settingsButton;
    [SerializeField] private UnityEngine.UI.Button restartRoomButton;
    [SerializeField] private UnityEngine.UI.Button restartLevelButton;
    [SerializeField] private UnityEngine.UI.Button mainMenuButton;

    [Header("Restart Confirmation Popup")]
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private TMP_Text confirmTitleText;
    [SerializeField] private TMP_Text confirmBodyText;
    [SerializeField] private UnityEngine.UI.Button confirmYesButton;
    [SerializeField] private UnityEngine.UI.Button confirmNoButton;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;

    private enum PendingAction { None, RestartRoom, RestartLevel }

    private PendingAction pendingAction = PendingAction.None;
    private bool openedConfirmFromPause;

    private void Awake()
    {
        EnsureEventSystem();
        Time.timeScale = 1f;
        SettingsUI.ApplyAudioSettings();
        IsMenuOpen = false;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);

        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        EnsureSettingsButton();
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (restartRoomButton != null) restartRoomButton.onClick.AddListener(() => OpenConfirm(PendingAction.RestartRoom, true));
        if (restartLevelButton != null) restartLevelButton.onClick.AddListener(() => OpenConfirm(PendingAction.RestartLevel, true));
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMainMenu);

        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(ConfirmPendingAction);
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(CancelConfirm);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        IsMenuOpen = false;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || CutscenePlayer.IsPlaying) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (SettingsUI.IsOpen || SettingsUI.WasClosedThisFrame)
            {
                if (SettingsUI.IsOpen) SettingsUI.Close();
                return;
            }
            if (confirmPanel != null && confirmPanel.activeSelf)
            {
                CancelConfirm();
            }
            else if (pausePanel != null && pausePanel.activeSelf)
            {
                ResumeGame();
            }
            else
            {
                OpenPauseMenu();
            }
            return;
        }

        bool shiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (!shiftHeld) return;

        if (keyboard.rKey.wasPressedThisFrame)
        {
            OpenConfirm(PendingAction.RestartRoom, pausePanel != null && pausePanel.activeSelf);
        }
        else if (keyboard.lKey.wasPressedThisFrame)
        {
            OpenConfirm(PendingAction.RestartLevel, pausePanel != null && pausePanel.activeSelf);
        }
    }

    public void OpenPauseMenu()
    {
        PlayClick();
        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);
        pendingAction = PendingAction.None;
        SetPaused(true);
    }

    public void ResumeGame()
    {
        PlayClick();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);
        pendingAction = PendingAction.None;
        SetPaused(false);
    }

    public void OpenSettings()
    {
        PlayClick();
        if (pausePanel != null) pausePanel.SetActive(false);

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();

        SettingsUI.Open(canvas, () =>
        {
            if (pausePanel != null) pausePanel.SetActive(true);
            SetPaused(true);
        }, PlayClick);
    }

    private void EnsureSettingsButton()
    {
        if (settingsButton != null || resumeButton == null) return;

        Transform group = resumeButton.transform.parent;
        if (group == null) return;

        settingsButton = Instantiate(resumeButton, group);
        settingsButton.name = "SettingsButton";
        settingsButton.onClick.RemoveAllListeners();

        TMP_Text label = settingsButton.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "SETTINGS";

        settingsButton.transform.SetSiblingIndex(resumeButton.transform.GetSiblingIndex() + 1);

        // Size buttons neatly so all 5 fit cleanly inside PauseWindow
        RectTransform groupRt = group as RectTransform;
        if (groupRt != null)
        {
            groupRt.sizeDelta = new Vector2(groupRt.sizeDelta.x, 340f);
            groupRt.anchoredPosition = new Vector2(groupRt.anchoredPosition.x, -68f);
        }

        UnityEngine.UI.VerticalLayoutGroup vlg = group.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        if (vlg != null) vlg.spacing = 12f;

        for (int i = 0; i < group.childCount; i++)
        {
            RectTransform childRt = group.GetChild(i) as RectTransform;
            if (childRt != null)
                childRt.sizeDelta = new Vector2(childRt.sizeDelta.x, 56f);
        }

        RectTransform windowRt = group.parent as RectTransform;
        if (windowRt != null && windowRt.sizeDelta.y < 580f)
            windowRt.sizeDelta = new Vector2(windowRt.sizeDelta.x, 580f);
    }

    public void OpenRestartRoomConfirm()
    {
        OpenConfirm(PendingAction.RestartRoom, pausePanel != null && pausePanel.activeSelf);
    }

    public void OpenRestartLevelConfirm()
    {
        OpenConfirm(PendingAction.RestartLevel, pausePanel != null && pausePanel.activeSelf);
    }

    private void OpenConfirm(PendingAction action, bool fromPause)
    {
        PlayClick();
        pendingAction = action;
        openedConfirmFromPause = fromPause;

        if (pausePanel != null) pausePanel.SetActive(false);

        if (confirmTitleText != null)
        {
            confirmTitleText.text = action == PendingAction.RestartRoom
                ? "RESTART ROOM?"
                : "RESTART LEVEL?";
        }

        if (confirmBodyText != null)
        {
            confirmBodyText.text = action == PendingAction.RestartRoom
                ? "Reset the current room from the last door?"
                : "Restart this entire level from the beginning?";
        }

        if (confirmPanel != null) confirmPanel.SetActive(true);
        SetPaused(true);
    }

    public void CancelConfirm()
    {
        PlayClick();
        pendingAction = PendingAction.None;

        if (confirmPanel != null) confirmPanel.SetActive(false);

        if (openedConfirmFromPause && pausePanel != null)
        {
            pausePanel.SetActive(true);
            SetPaused(true);
        }
        else
        {
            SetPaused(false);
        }
    }

    public void ConfirmPendingAction()
    {
        PlayClick();
        PendingAction actionToRun = pendingAction;
        pendingAction = PendingAction.None;
        SetPaused(false);

        if (actionToRun == PendingAction.RestartRoom)
        {
            SaveSystem.LoadScene(SceneManager.GetActiveScene().name);
        }
        else if (actionToRun == PendingAction.RestartLevel)
        {
            SaveSystem.ClearCheckpoint();
            string target = string.IsNullOrEmpty(levelStartScene)
                ? SceneManager.GetActiveScene().name
                : levelStartScene;
            SaveSystem.LoadScene(target);
        }
    }

    public void ReturnToMainMenu()
    {
        PlayClick();
        SetPaused(false);
        SaveSystem.LoadScene(mainMenuScene);
    }

    private void SetPaused(bool paused)
    {
        IsMenuOpen = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    private void PlayClick()
    {
        SettingsUI.PlaySFX(clickClip, sfxSource != null ? sfxSource.volume : 0.7f);
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }
}
