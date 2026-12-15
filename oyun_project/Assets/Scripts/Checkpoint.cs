using UnityEngine;
using UnityEngine.SceneManagement;

public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Visuals")]
    [SerializeField] private SpriteRenderer beaconRenderer;
    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;
    [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.25f);

    [Header("Feedback (Optional)")]
    [SerializeField] private AudioClip saveSound;
    [SerializeField] private string hudMessage = "Checkpoint saved!";

    private bool isActivated;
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
                MovePlayerTo(savedPos);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isActivated) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

        ActivateCheckpoint();
    }

    public void ActivateCheckpoint()
    {
        if (isActivated) return;
        isActivated = true;

        ApplyVisuals();

        string sceneName = SceneManager.GetActiveScene().name;
        SaveSystem.SaveCheckpoint(sceneName, GetRespawnPosition());

        if (saveSound != null)
            AudioSource.PlayClipAtPoint(saveSound, transform.position, 0.85f);

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null && !string.IsNullOrEmpty(hudMessage))
            hud.ShowThought(hudMessage);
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

    private static void MovePlayerTo(Vector3 respawnPos)
    {
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player == null) return;

        player.transform.position = new Vector3(respawnPos.x, respawnPos.y, player.transform.position.z);

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        Camera cam = Camera.main;
        if (cam != null)
            cam.transform.position = new Vector3(respawnPos.x, respawnPos.y, cam.transform.position.z);
    }
}
