using UnityEngine;

/// <summary>
/// Drop-in <see cref="IHearNoise"/> for ground robots / robo-dogs. When it hears a Decoy it enters an
/// Investigate state: disables the normal patrol behaviours, walks to the noise, waits there, and when
/// the noise expires restores patrol. Respects <see cref="IStunnable"/> (does nothing while stunned).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class NoiseInvestigator : MonoBehaviour, IHearNoise
{
    [Tooltip("Patrol / chase scripts to pause while investigating.")]
    [SerializeField] private MonoBehaviour[] patrolBehaviours;
    [SerializeField, Min(0.1f)] private float investigateSpeed = 3.5f;
    [SerializeField, Min(0.05f)] private float arriveDistance = 0.5f;
    [Tooltip("Flying drones can move vertically too.")]
    [SerializeField] private bool canFly = false;
    [Tooltip("Optional '?' / alert icon shown while investigating.")]
    [SerializeField] private GameObject investigateIndicator;
    [SerializeField] private AudioClip alertSound;

    private Rigidbody2D rb;
    private IStunnable stunnable;
    private Vector2 target;
    private float investigateUntil;
    private bool investigating;

    public bool IsInvestigating => investigating;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stunnable = GetComponent<IStunnable>();
        if (investigateIndicator != null) investigateIndicator.SetActive(false);
    }

    public void HearNoise(Vector2 noisePosition, float until, Object source)
    {
        if (stunnable != null && stunnable.IsStunned) return;

        target = noisePosition;
        investigateUntil = Mathf.Max(investigateUntil, until);
        if (!investigating) BeginInvestigation();
    }

    private void BeginInvestigation()
    {
        investigating = true;
        SetPatrol(false);
        if (investigateIndicator != null) investigateIndicator.SetActive(true);
        if (alertSound != null) AudioSource.PlayClipAtPoint(alertSound, transform.position, 0.6f);
    }

    private void EndInvestigation()
    {
        investigating = false;
        SetPatrol(true);
        if (investigateIndicator != null) investigateIndicator.SetActive(false);
        if (rb != null) rb.linearVelocity = new Vector2(0f, canFly ? 0f : rb.linearVelocity.y);
    }

    private void FixedUpdate()
    {
        if (!investigating) return;
        if (Time.time >= investigateUntil) { EndInvestigation(); return; }
        if (stunnable != null && stunnable.IsStunned) return;
        SetPatrol(false); // keep patrol paused even if a stun-reboot re-enabled it

        Vector2 pos = rb.position;
        Vector2 to = target - pos;
        if (!canFly) to.y = 0f;

        if (to.magnitude <= arriveDistance)
        {
            rb.linearVelocity = new Vector2(0f, canFly ? 0f : rb.linearVelocity.y);
            return;
        }

        Vector2 dir = to.normalized;
        rb.linearVelocity = canFly ? dir * investigateSpeed : new Vector2(dir.x * investigateSpeed, rb.linearVelocity.y);

        // Face the noise (same localScale-flip convention as PlayerMovement).
        if (Mathf.Abs(dir.x) > 0.01f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * Mathf.Sign(dir.x);
            transform.localScale = s;
        }
    }

    private void SetPatrol(bool enabledState)
    {
        if (patrolBehaviours == null) return;
        foreach (MonoBehaviour mb in patrolBehaviours)
            if (mb != null && mb != this) mb.enabled = enabledState;
    }

    private void OnDrawGizmosSelected()
    {
        if (!investigating) return;
        Gizmos.color = new Color(0.95f, 0.35f, 0.13f, 0.8f);
        Gizmos.DrawLine(transform.position, target);
    }
}
