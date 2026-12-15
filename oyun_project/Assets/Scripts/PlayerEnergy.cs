using UnityEngine;

public class PlayerEnergy : MonoBehaviour
{
    [Header("Energy / Stamina Pool")]
    [SerializeField, Min(1)] private int maxEnergy = 10;
    [SerializeField, Min(0)] private int startingEnergy = 10;

    private int currentEnergy;
    private GameHUD hud;

    public int MaxEnergy => maxEnergy;
    public int CurrentEnergy => currentEnergy;
    public bool IsFull => currentEnergy >= maxEnergy;

    private void Awake()
    {
        currentEnergy = Mathf.Clamp(startingEnergy, 0, maxEnergy);
    }

    private void Start()
    {
        hud = FindFirstObjectByType<GameHUD>();
        RefreshHUD();
    }

    public bool HasEnergy(int cost)
    {
        return cost <= 0 || currentEnergy >= cost;
    }

    public bool TrySpendEnergy(int cost)
    {
        if (cost <= 0) return true;

        if (currentEnergy < cost)
        {
            if (hud == null) hud = FindFirstObjectByType<GameHUD>();
            if (hud != null)
                hud.ShowThought("Not enough energy! Recharge at a Checkpoint or Charge Box.");
            return false;
        }

        currentEnergy = Mathf.Max(0, currentEnergy - cost);
        RefreshHUD();
        return true;
    }

    public void AddCharge(int amount)
    {
        if (amount <= 0) return;

        currentEnergy = Mathf.Min(maxEnergy, currentEnergy + amount);
        RefreshHUD();
    }

    public void RechargeFull()
    {
        currentEnergy = maxEnergy;
        RefreshHUD();
    }

    private void RefreshHUD()
    {
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        if (hud != null)
            hud.SetEnergy(currentEnergy, maxEnergy);
    }
}
