using UnityEngine;

public class WinScreenUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string firstLevelScene = "Level1";
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Buttons")]
    [SerializeField] private UnityEngine.UI.Button playAgainButton;
    [SerializeField] private UnityEngine.UI.Button mainMenuButton;

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip clickClip;

    private void Awake()
    {
        SettingsUI.ApplyAudioSettings();

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    public void OnPlayAgainClicked()
    {
        PlayClick();
        Time.timeScale = 1f;
        SaveSystem.ClearSave();
        SaveSystem.SaveProgress(firstLevelScene);
        SaveSystem.LoadScene(firstLevelScene);
    }

    public void OnMainMenuClicked()
    {
        PlayClick();
        Time.timeScale = 1f;
        SaveSystem.LoadScene(mainMenuScene);
    }

    private void PlayClick()
    {
        SettingsUI.PlaySFX(clickClip, sfxSource != null ? sfxSource.volume : 0.7f);
    }
}
