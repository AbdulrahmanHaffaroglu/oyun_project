using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SwitchAndBarrier : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private bool requireKeyPress = true;
    [SerializeField] private bool pulseGunOnly = false;
    [SerializeField] private bool toggleable = false;
    [SerializeField] private bool startActivated = false;

    [Header("Targets")]
    [SerializeField] private GameObject[] barriersToDisable;
    [SerializeField] private GameObject[] objectsToEnable;
    [SerializeField] private FanUpdraft[] fansToPower;
    [SerializeField] private DoorTrigger[] doorsToUnlock;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer indicatorRenderer;
    [SerializeField] private Color offColor = new Color(0.95f, 0.35f, 0.18f, 1f);
    [SerializeField] private Color onColor = new Color(0.25f, 0.88f, 0.95f, 1f);
    [SerializeField] private AudioClip switchSound;

    private bool isActivated;
    private bool playerInRange;

    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        bool savedOn = !toggleable && SaveSystem.HasLevelFlag(sceneName, "Switch:" + gameObject.name);
        isActivated = startActivated || savedOn;
        ApplyState();
    }

    private void Update()
    {
        if (!requireKeyPress || !playerInRange || PauseAndRestartUI.IsMenuOpen) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            if (pulseGunOnly)
            {
                GameHUD hud = FindFirstObjectByType<GameHUD>();
                if (hud != null)
                    hud.ShowThought("High-voltage fusebox! Shoot it with the Pulse Gun [2] to disable the barrier.");
                return;
            }
            TriggerSwitch();
        }
    }

    public void TriggerSwitch()
    {
        if (isActivated && !toggleable) return;

        isActivated = !isActivated;
        ApplyState();

        if (isActivated && !toggleable)
            SaveSystem.MarkLevelFlag(SceneManager.GetActiveScene().name, "Switch:" + gameObject.name);

        SettingsUI.PlaySFX(switchSound);
    }

    private void ApplyState()
    {
        if (barriersToDisable != null)
        {
            for (int i = 0; i < barriersToDisable.Length; i++)
            {
                if (barriersToDisable[i] != null)
                    barriersToDisable[i].SetActive(!isActivated);
            }
        }

        if (objectsToEnable != null)
        {
            for (int i = 0; i < objectsToEnable.Length; i++)
            {
                if (objectsToEnable[i] != null)
                    objectsToEnable[i].SetActive(isActivated);
            }
        }

        if (fansToPower != null)
        {
            for (int i = 0; i < fansToPower.Length; i++)
            {
                if (fansToPower[i] != null)
                    fansToPower[i].SetPowered(isActivated);
            }
        }

        if (doorsToUnlock != null)
        {
            for (int i = 0; i < doorsToUnlock.Length; i++)
            {
                if (doorsToUnlock[i] != null)
                    doorsToUnlock[i].SetLocked(!isActivated);
            }
        }

        if (indicatorRenderer != null)
            indicatorRenderer.color = isActivated ? onColor : offColor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        playerInRange = true;
        if (!requireKeyPress && !pulseGunOnly)
            TriggerSwitch();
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
