using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class DecoyPlate : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private bool activateOnDecoyOnly = false;
    [SerializeField] private bool activateOnPlayer = true;
    [SerializeField] private bool activateOnEnemy = true;
    [SerializeField] private bool stayActivated = false;
    [SerializeField] private float holdDuration = 0f;

    [Header("Targets (Optional)")]
    [SerializeField] private GameObject[] barriersToDisable;
    [SerializeField] private DoorTrigger[] doorsToUnlock;
    [SerializeField] private UnityEvent onActivated;
    [SerializeField] private UnityEvent onDeactivated;

    [Header("Visuals (Optional)")]
    [SerializeField] private SpriteRenderer indicatorRenderer;
    [SerializeField] private Color inactiveColor = new Color(0.95f, 0.4f, 0.18f, 1f);
    [SerializeField] private Color activeColor = new Color(0.25f, 0.9f, 0.95f, 1f);

    private int objectsOnPlate;
    private bool isActive;
    private float holdUntilTime;

    public bool IsPressed => isActive;

    private void Start()
    {
        if (stayActivated && SaveSystem.HasLevelFlag(SceneManager.GetActiveScene().name, "Plate:" + gameObject.name))
        {
            SetPlateState(true);
            return;
        }
        ApplyVisuals();
    }

    private void Update()
    {
        if (isActive && !stayActivated && objectsOnPlate == 0 && holdDuration > 0f && Time.time >= holdUntilTime)
            SetPlateState(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!CanTrigger(other)) return;

        objectsOnPlate++;
        if (holdDuration > 0f)
            holdUntilTime = Time.time + holdDuration;
        if (!isActive)
            SetPlateState(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!CanTrigger(other)) return;

        objectsOnPlate = Mathf.Max(0, objectsOnPlate - 1);
        if (objectsOnPlate == 0 && isActive && !stayActivated)
        {
            if (holdDuration <= 0f || Time.time >= holdUntilTime)
                SetPlateState(false);
        }
    }

    private void SetPlateState(bool active)
    {
        isActive = active;

        if (barriersToDisable != null)
        {
            for (int i = 0; i < barriersToDisable.Length; i++)
            {
                if (barriersToDisable[i] != null)
                    barriersToDisable[i].SetActive(!isActive);
            }
        }

        if (doorsToUnlock != null)
        {
            for (int i = 0; i < doorsToUnlock.Length; i++)
            {
                if (doorsToUnlock[i] != null)
                    doorsToUnlock[i].SetLocked(!isActive);
            }
        }

        if (isActive && stayActivated)
            SaveSystem.MarkLevelFlag(SceneManager.GetActiveScene().name, "Plate:" + gameObject.name);

        ApplyVisuals();

        if (isActive) onActivated?.Invoke();
        else onDeactivated?.Invoke();
    }

    private void ApplyVisuals()
    {
        if (indicatorRenderer != null)
            indicatorRenderer.color = isActive ? activeColor : inactiveColor;
    }

    private bool CanTrigger(Collider2D other)
    {
        if (other.CompareTag("DecoyPlate")) return false;
        if (activateOnDecoyOnly)
            return other.GetComponentInParent<DecoyDevice>() != null;
        if (activateOnPlayer && (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null))
            return true;
        if (activateOnEnemy && other.CompareTag("Enemy"))
            return true;
        return other.attachedRigidbody != null && other.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.15f, 0.7f);
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
            Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);
    }
}
