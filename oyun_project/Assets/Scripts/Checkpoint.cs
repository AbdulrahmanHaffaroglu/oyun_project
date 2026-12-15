using UnityEngine;
using UnityEngine.SceneManagement;

public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Visuals")]
    [SerializeField] private SpriteRenderer beaconRenderer;
    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;
    [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.25f);

    [Header("Energy Recharge")]
    [SerializeField] private bool rechargeEnergy = true;
    [SerializeField] private float rechargeCooldown = 2f;

    [Header("Checkpoint Shield")]
    [SerializeField, Min(0f)] private float shieldDuration = 3f;
    [SerializeField] private bool activateShieldOnTouch = true;
    [SerializeField] private bool activateShieldOnRespawn = true;

    [Header("Feedback (Optional)")]
    [SerializeField] private AudioClip saveSound;
    [SerializeField] private string hudMessage = "Checkpoint saved & energy recharged!";
    [SerializeField] private string rechargeMessage = "Energy recharged!";

    private bool isActivated;
    private float nextRechargeTime;
    private static int lastAppliedFrame = -1;

    private void Awake()
    {
        if (beaconRenderer == null)
            beaconRenderer = GetComponent<SpriteRenderer>();

        ApplyVisuals();
    }

    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!SaveSystem.TryGetCheckpoint(sceneName, out Vector3 savedPos))
            return;

        Vector3 myRespawnPos = GetRespawnPosition();
        if (Vector2.Distance(savedPos, myRespawnPos) < 0.75f)
        {
            isActivated = true;
            ApplyVisuals();

            if (lastAppliedFrame != Time.frameCount)
            {
                lastAppliedFrame = Time.frameCount;
                Transform respawnedPlayer = MovePlayerTo(savedPos);
                if (activateShieldOnRespawn && respawnedPlayer != null)
                    ActivateShieldFor(respawnedPlayer);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        GameObject player = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;

        if (!isActivated)
        {
            ActivateCheckpoint(player);
        }
        else
        {
            TryRechargePlayer(player, true);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isActivated || !rechargeEnergy || !IsPlayer(other)) return;

        GameObject player = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        TryRechargePlayer(player, true);
    }

    public void ActivateCheckpoint()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        ActivateCheckpoint(pm != null ? pm.gameObject : null);
    }

    public void ActivateCheckpoint(GameObject player)
    {
        if (isActivated) return;
        isActivated = true;

        ApplyVisuals();

        string sceneName = SceneManager.GetActiveScene().name;
        SaveSystem.SaveCheckpoint(sceneName, GetRespawnPosition());

        if (player != null)
        {
            TryRechargePlayer(player, false);
            if (activateShieldOnTouch)
                ActivateShieldFor(player.transform);
        }

        SettingsUI.PlaySFX(saveSound, 0.85f);

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null && !string.IsNullOrEmpty(hudMessage))
            hud.ShowThought(hudMessage);
    }

    private void TryRechargePlayer(GameObject player, bool showFeedback)
    {
        if (!rechargeEnergy || player == null || Time.time < nextRechargeTime)
            return;

        PlayerEnergy energy = player.GetComponentInParent<PlayerEnergy>();
        if (energy != null)
        {
            if (energy.IsFull) return;
            energy.RechargeFull();
        }
        else
        {
            player.SendMessage("RechargeFull", SendMessageOptions.DontRequireReceiver);
        }

        nextRechargeTime = Time.time + rechargeCooldown;

        if (showFeedback)
        {
            SettingsUI.PlaySFX(saveSound, 0.65f);

            GameHUD hud = FindFirstObjectByType<GameHUD>();
            if (hud != null && !string.IsNullOrEmpty(rechargeMessage))
                hud.ShowThought(rechargeMessage);
        }
    }

    private void ActivateShieldFor(Transform playerTransform)
    {
        if (shieldDuration <= 0f || playerTransform == null) return;
        PlayerShield.ActivateTemporary(playerTransform, shieldDuration);
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
    }

    private Vector3 GetRespawnPosition()
    {
        return transform.position + new Vector3(respawnOffset.x, respawnOffset.y, 0f);
    }

    private void ApplyVisuals()
    {
        if (beaconRenderer == null) return;

        if (isActivated && activeSprite != null)
            beaconRenderer.sprite = activeSprite;
        else if (!isActivated && inactiveSprite != null)
            beaconRenderer.sprite = inactiveSprite;

        beaconRenderer.color = Color.white;
    }

    private static Transform MovePlayerTo(Vector3 respawnPos)
    {
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player == null) return null;

        player.transform.position = new Vector3(respawnPos.x, respawnPos.y, player.transform.position.z);
        Physics2D.SyncTransforms();

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        Camera cam = Camera.main;
        if (cam != null)
            cam.transform.position = new Vector3(respawnPos.x, respawnPos.y, cam.transform.position.z);

        return player.transform;
    }
}
