using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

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

        string sceneName = SceneManager.GetActiveScene().name;
        if (SaveSystem.HasLevelFlag(sceneName, GetFlagId()))
        {
            isCollected = true;
            PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
            if (pm != null)
                GrantToPlayer(pm.gameObject, true);

            onPickedUp?.Invoke();
            Destroy(gameObject);
        }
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

        SaveSystem.MarkLevelFlag(SceneManager.GetActiveScene().name, GetFlagId());
        GrantToPlayer(player, true);

        SettingsUI.PlaySFX(pickupSound, 0.9f);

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

    private void GrantToPlayer(GameObject player, bool equip)
    {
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
            manager.AddGadget(gadgetToGrant, equip);
        }
        else
        {
            player.SendMessage("UnlockGadget", weaponName, SendMessageOptions.DontRequireReceiver);
        }
    }

    private string GetFlagId()
    {
        return "Pickup:" + gameObject.name;
    }
}
