using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Attach to the Player (Dr. Watt). Holds up to 6 gadgets, switches with keys 1-6 or the scroll
/// wheel, aims toward the mouse cursor in 2D world space, and forwards Left/Right Click.
/// Uses the same New Input System polling style as PlayerMovement.
/// </summary>
[DisallowMultipleComponent]
public class GadgetManager : MonoBehaviour
{
    private const int MaxSlots = 6;

    [Header("Gadgets (slot order: key 1, 2, 3 ...)")]
    [SerializeField] private List<Gadget> gadgets = new List<Gadget>();
    [Tooltip("Auto-register Gadget components found on child objects.")]
    [SerializeField] private bool autoCollectChildren = true;
    [SerializeField, Min(0)] private int startingSlot = 0;
    [Tooltip("Force-grant Energy Shield on Awake in any scene (auto-enabled in Level4 & BossBattle).")]
    [SerializeField] private bool startWithShield = false;

    [Header("Aiming")]
    [Tooltip("Pivot at the player's hand rotated to face the cursor (GunPivot).")]
    [SerializeField] private Transform aimPivot;
    [Tooltip("SpriteRenderer on GunPivot that displays the currently held gadget sprite.")]
    [SerializeField] private SpriteRenderer gunRenderer;
    [Tooltip("Flip the player sprite horizontally to face the mouse cursor.")]
    [SerializeField] private bool flipPlayerTowardMouse = true;
    [Tooltip("Where projectiles spawn. If empty, uses player position + Muzzle Distance along the aim.")]
    [SerializeField] private Transform muzzle;
    [SerializeField, Min(0f)] private float muzzleDistance = 0.8f;
    [SerializeField] private Vector2 aimOriginOffset = new Vector2(0f, 0.2f);
    [Tooltip("Camera used for mouse->world conversion. Defaults to Camera.main.")]
    [SerializeField] private Camera aimCamera;

    [Header("Input")]
    [SerializeField] private bool scrollWheelSwitching = true;

    [Header("HUD (Optional - auto-found)")]
    [SerializeField] private GameHUD hud;

    private PlayerMovement playerMovement;
    private int currentIndex = -1;

    public Gadget Current => IsValid(currentIndex) ? gadgets[currentIndex] : null;
    public int CurrentIndex => currentIndex;
    public Vector2 AimWorldPoint { get; private set; }
    public Vector2 AimDirection { get; private set; } = Vector2.right;
    public Vector2 AimOrigin => (Vector2)transform.position + aimOriginOffset;
    public Vector2 MuzzlePosition => muzzle != null ? (Vector2)muzzle.position : AimOrigin + AimDirection * muzzleDistance;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        if (gunRenderer == null && aimPivot != null)
            gunRenderer = aimPivot.GetComponentInChildren<SpriteRenderer>(true);
        if (gunRenderer != null && gunRenderer.sortingLayerID == 0)
            GadgetUtility.ApplyForegroundSorting(gunRenderer, Mathf.Max(gunRenderer.sortingOrder, 6));

        if (autoCollectChildren)
        {
            foreach (Gadget g in GetComponentsInChildren<Gadget>(true))
                if (!gadgets.Contains(g)) gadgets.Add(g);
        }
        gadgets.RemoveAll(g => g == null);

        string activeScene = SceneManager.GetActiveScene().name;
        if (startWithShield || activeScene == "Level4" || activeScene == "BossBattle")
            EnsureShieldGadget(false);

        if (gadgets.Count > MaxSlots) gadgets.RemoveRange(MaxSlots, gadgets.Count - MaxSlots);
        foreach (Gadget g in gadgets) g.Bind(this);
    }

    private void Start()
    {
        if (aimCamera == null) aimCamera = Camera.main;
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        Equip(Mathf.Clamp(startingSlot, 0, Mathf.Max(0, gadgets.Count - 1)));
    }

    private void Update()
    {
        if (PauseAndRestartUI.IsMenuOpen) return;

        UpdateAim();
        HandleSwitching();
        SyncHandSprite();

        Mouse mouse = Mouse.current;
        Gadget current = Current;
        if (mouse == null || current == null) return;

        if (mouse.leftButton.wasPressedThisFrame) current.Primary();
        if (mouse.rightButton.wasPressedThisFrame) current.Secondary();
    }

    /// <summary>Equip a slot (0-based). Also callable from UI buttons.</summary>
    public void Equip(int index)
    {
        if (!IsValid(index) || index == currentIndex) return;

        if (Current != null) Current.OnUnequipped();
        currentIndex = index;
        Current.OnEquipped();

        if (hud != null) hud.SetActiveInvention(Current.Icon, Current.GadgetName);
        SyncHandSprite();
    }

    private void SyncHandSprite()
    {
        if (gunRenderer == null) return;
        Sprite s = Current != null ? Current.CurrentHandSprite : null;
        gunRenderer.sprite = s;
        gunRenderer.enabled = s != null;
    }

    public void AddGadget(Gadget gadget, bool equip = true)
    {
        if (gadget == null || gadgets.Contains(gadget) || gadgets.Count >= MaxSlots) return;
        gadgets.Add(gadget);
        gadget.Bind(this);
        if (equip) Equip(gadgets.Count - 1);
    }

    /// <summary>Called via WeaponPickup.SendMessage("UnlockGadget", weaponName) when picking up Energy Shield.</summary>
    public void UnlockGadget(string gadgetName)
    {
        if (string.IsNullOrEmpty(gadgetName)) return;
        if (gadgetName.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0)
            EnsureShieldGadget(true);
    }

    private void EnsureShieldGadget(bool equip)
    {
        for (int i = 0; i < gadgets.Count; i++)
        {
            if (gadgets[i] is ShieldGadget)
            {
                if (equip) Equip(i);
                return;
            }
        }
        if (gadgets.Count >= MaxSlots) return;

        Transform holder = transform.Find("Gadgets");
        GameObject target = holder != null ? holder.gameObject : gameObject;
        ShieldGadget shield = target.GetComponent<ShieldGadget>();
        if (shield == null) shield = target.AddComponent<ShieldGadget>();

        gadgets.Add(shield);
        shield.Bind(this);
        if (equip) Equip(gadgets.Count - 1);
    }

    private void UpdateAim()
    {
        Mouse mouse = Mouse.current;
        if (aimCamera == null) aimCamera = Camera.main;

        if (mouse != null && aimCamera != null)
        {
            Vector2 screen = mouse.position.ReadValue();
            float depth = Mathf.Abs(aimCamera.transform.position.z - transform.position.z);
            AimWorldPoint = aimCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        }
        else
        {
            // No mouse/camera: aim where the player faces (PlayerMovement flips localScale.x).
            AimWorldPoint = AimOrigin + new Vector2(transform.localScale.x < 0f ? -1f : 1f, 0f);
        }

        Vector2 dir = AimWorldPoint - AimOrigin;
        if (dir.sqrMagnitude > 0.0001f) AimDirection = dir.normalized;

        if (flipPlayerTowardMouse && playerMovement != null && Mathf.Abs(AimDirection.x) > 0.05f)
            playerMovement.SetFacing(AimDirection.x > 0f);

        if (aimPivot != null)
        {
            float worldAngle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
            // Compensate for the player's horizontal flip so the pivot still points at the cursor.
            bool parentFlipped = transform.lossyScale.x < 0f;
            float localAngle = Mathf.DeltaAngle(0f, parentFlipped ? 180f - worldAngle : worldAngle);
            aimPivot.localRotation = Quaternion.Euler(0f, 0f, localAngle);

            // Prevent the gun from appearing upside down when rotated past vertical.
            Vector3 s = aimPivot.localScale;
            float absY = Mathf.Abs(s.y);
            s.y = Mathf.Abs(localAngle) > 90f ? -absY : absY;
            aimPivot.localScale = s;
        }
    }

    private void HandleSwitching()
    {
        if (gadgets.Count == 0) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            int max = Mathf.Min(gadgets.Count, MaxSlots);
            for (int i = 0; i < max; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    Equip(i);
                    return;
                }
            }
        }

        Mouse mouse = Mouse.current;
        if (scrollWheelSwitching && mouse != null && gadgets.Count > 1)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.01f) Equip((currentIndex - 1 + gadgets.Count) % gadgets.Count);
            else if (scroll < -0.01f) Equip((currentIndex + 1) % gadgets.Count);
        }
    }

    private bool IsValid(int index) => index >= 0 && index < gadgets.Count && gadgets[index] != null;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Gadget.TechCyan;
        Vector2 origin = (Vector2)transform.position + aimOriginOffset;
        Gizmos.DrawLine(origin, Application.isPlaying ? AimWorldPoint : origin + Vector2.right * 2f);
    }
}
