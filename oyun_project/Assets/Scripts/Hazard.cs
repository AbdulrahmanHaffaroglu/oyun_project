using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Hazard : MonoBehaviour
{
    [Header("Timing (Optional)")]
    [SerializeField] private bool isTimed = false;
    [SerializeField] private float activeTime = 2f;
    [SerializeField] private float inactiveTime = 2f;
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private bool startActive = true;
    [SerializeField] private bool disableColliderWhenOff = true;

    [Header("Visual Feedback (Optional)")]
    [SerializeField] private GameObject activeVisual;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color activeColor = new Color(1f, 0.42f, 0.15f, 1f);
    [SerializeField] private Color inactiveColor = new Color(0.35f, 0.4f, 0.48f, 0.45f);

    private Collider2D hazardCollider;
    private bool isActive;
    private bool hasKilled;
    private float disabledUntil;
    private Coroutine stunRoutine;

    private void Awake()
    {
        hazardCollider = GetComponent<Collider2D>();
        isActive = !isTimed || startActive;
        ApplyVisualState();
    }

    private IEnumerator Start()
    {
        if (!isTimed) yield break;

        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        while (true)
        {
            if (Time.time < disabledUntil)
            {
                yield return null;
                continue;
            }

            yield return new WaitForSeconds(isActive ? activeTime : inactiveTime);
            if (Time.time < disabledUntil) continue;

            isActive = !isActive;
            ApplyVisualState();
        }
    }

    public void DisableTemporarily(float duration)
    {
        if (duration <= 0f || !gameObject.activeInHierarchy) return;

        disabledUntil = Mathf.Max(disabledUntil, Time.time + duration);
        isActive = false;
        ApplyVisualState();

        if (!isTimed)
        {
            if (stunRoutine != null) StopCoroutine(stunRoutine);
            stunRoutine = StartCoroutine(RestoreStaticHazard());
        }
    }

    private IEnumerator RestoreStaticHazard()
    {
        while (Time.time < disabledUntil)
            yield return null;

        isActive = true;
        ApplyVisualState();
        stunRoutine = null;
    }

    public void SetHazardActive(bool active)
    {
        isActive = active;
        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        if (hazardCollider != null && disableColliderWhenOff)
            hazardCollider.enabled = isActive;

        if (activeVisual != null)
            activeVisual.SetActive(isActive);

        if (spriteRenderer != null && isTimed)
            spriteRenderer.color = isActive ? activeColor : inactiveColor;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryKill(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryKill(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryKill(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryKill(collision.collider);
    }

    private void TryKill(Collider2D other)
    {
        if (!isActive || hasKilled) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

        hasKilled = true;
        SaveSystem.LoadScene(SceneManager.GetActiveScene().name);
    }
}
