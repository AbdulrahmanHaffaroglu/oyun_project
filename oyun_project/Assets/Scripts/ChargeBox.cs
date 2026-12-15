using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ChargeBox : MonoBehaviour
{
    [Header("Charge Settings")]
    [SerializeField] private int chargeAmount = 10;
    [SerializeField] private float rechargeCooldown = 3f;
    [SerializeField] private bool requireKeyPress = false;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer boxRenderer;
    [SerializeField] private Sprite readySprite;
    [SerializeField] private Sprite rechargingSprite;
    [SerializeField] private AudioClip chargeSound;
    [SerializeField] private string hudMessage = "Gadget charge restored!";
    [SerializeField] private UnityEvent onCharged;

    private bool isReady = true;
    private GameObject playerInRange;

    public bool IsReady => isReady;

    private void Awake()
    {
        if (boxRenderer == null)
            boxRenderer = GetComponent<SpriteRenderer>();

        ApplyVisuals();
    }

    private void Update()
    {
        if (!requireKeyPress || !isReady || playerInRange == null || PauseAndRestartUI.IsMenuOpen)
            return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            GiveCharge(playerInRange);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        playerInRange = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        if (!requireKeyPress && isReady)
            GiveCharge(playerInRange);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (requireKeyPress || !isReady || !IsPlayer(other)) return;

        GameObject player = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
        GiveCharge(player);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (IsPlayer(other))
            playerInRange = null;
    }

    public void GiveCharge(GameObject player)
    {
        if (!isReady || player == null) return;

        PlayerEnergy energy = player.GetComponentInParent<PlayerEnergy>();
        if (energy != null && energy.IsFull) return;

        isReady = false;
        ApplyVisuals();

        if (energy != null)
        {
            energy.AddCharge(chargeAmount);
        }
        else
        {
            // Fallback hook if another energy component is used
            player.SendMessage("AddCharge", chargeAmount, SendMessageOptions.DontRequireReceiver);
            player.SendMessage("RestoreCharge", chargeAmount, SendMessageOptions.DontRequireReceiver);
            player.SendMessage("RefillEnergy", chargeAmount, SendMessageOptions.DontRequireReceiver);
            player.SendMessage("RechargeFull", SendMessageOptions.DontRequireReceiver);
        }

        if (chargeSound != null)
            AudioSource.PlayClipAtPoint(chargeSound, transform.position, 0.85f);

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null && !string.IsNullOrEmpty(hudMessage))
            hud.ShowThought(hudMessage);

        onCharged?.Invoke();

        if (rechargeCooldown > 0f)
            StartCoroutine(RechargeRoutine());
    }

    private IEnumerator RechargeRoutine()
    {
        yield return new WaitForSeconds(rechargeCooldown);
        isReady = true;
        ApplyVisuals();
    }

    private void ApplyVisuals()
    {
        if (boxRenderer == null) return;

        if (isReady && readySprite != null)
            boxRenderer.sprite = readySprite;
        else if (!isReady && rechargingSprite != null)
            boxRenderer.sprite = rechargingSprite;

        boxRenderer.color = Color.white;
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
    }
}
