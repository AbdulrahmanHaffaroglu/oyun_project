using UnityEngine;

public class ThoughtZone : MonoBehaviour
{
    [TextArea(2, 4)]
    [SerializeField] private string thoughtMessage = "The doors are locked... X-Prime is watching me. I need to find another way.";
    [SerializeField] private bool showOnEnter = true;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool clearOnExit = false;

    private bool hasTriggered;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud == null) return;

        hud.SetZoneThought(thoughtMessage);

        if (showOnEnter && (!triggerOnce || !hasTriggered))
        {
            hasTriggered = true;
            hud.ShowThought(thoughtMessage);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!clearOnExit || !IsPlayer(other)) return;

        GameHUD hud = FindFirstObjectByType<GameHUD>();
        if (hud != null)
            hud.ClearZoneThought();
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
    }
}
