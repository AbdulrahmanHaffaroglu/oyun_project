using UnityEngine;
using UnityEngine.Events;

public class WeaponPickup : MonoBehaviour
{
    [Header("Gadget Unlock")]
    [SerializeField] private string weaponName = "Pulse Gun";
    [TextArea(2, 3)]
    [SerializeField] private string pickupHint = "";
    [Tooltip("Optional child Gadget component to grant & equip directly via GadgetManager.AddGadget().")]
    [SerializeField] private Gadget gadgetToGrant;

    [Header("Visuals & Audio (Optional)")]
    [SerializeField] private SpriteRenderer glowRenderer;
    [SerializeField] private float hoverAmplitude = 0.15f;
    [SerializeField] private float hoverSpeed = 2.5f;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private UnityEvent onPickedUp;

    private Vector3 startPosition;
    private bool isCollected;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        if (isCollected) return;

        float yOffset = Mathf.Sin(Time.time * hoverSpeed) * hoverAmplitude;
        transform.position = startPosition + new Vector3(0f, yOffset, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected) return;
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerMovement>() == null) return;

        Collect(other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject);
    }

    private void Collect(GameObject player)
    {
        isCollected = true;

        GadgetManager manager = player.GetComponentInParent<GadgetManager>();
        if (manager == null)
            manager = player.GetComponentInChildren<GadgetManager>();

        if (manager != null && gadgetToGrant != null)
        {
            Transform gadgetsRoot = manager.transform.Find("Gadgets");
            Transform parentTarget = gadgetsRoot != null ? gadgetsRoot : manager.transform;
            gadgetToGrant.transform.SetParent(parentTarget, false);
            gadgetToGrant.transform.localPosition = Vector3.zero;
            gadgetToGrant.gameObject.SetActive(true);
            manager.AddGadget(gadgetToGrant, true);
        }
        else
        {
            // Fallback hook for upcoming gadgets (e.g. Energy Shield) once teammate merges ShieldGadget
            player.SendMessage("UnlockGadget", weaponName, SendMessageOptions.DontRequireReceiver);
        }

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.9f);

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null)
        {
            string msg = string.IsNullOrEmpty(pickupHint)
                ? $"Acquired {weaponName}! Press number keys or scroll to equip."
                : pickupHint;
            hud.ShowThought(msg);
        }

        onPickedUp?.Invoke();
        Destroy(gameObject);
    }
}
