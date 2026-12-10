using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CeilingCrusher : MonoBehaviour
{
    [Header("Crusher Cycle")]
    [SerializeField] private float dropDistance = 4f;
    [SerializeField] private float slamSpeed = 14f;
    [SerializeField] private float riseSpeed = 3f;
    [SerializeField] private float waitAtTop = 1.5f;
    [SerializeField] private float waitAtBottom = 0.6f;
    [SerializeField] private float startDelay = 0f;
    [SerializeField] private bool onlyKillWhileSlamming = true;

    private Vector3 topPosition;
    private Vector3 bottomPosition;
    private Rigidbody2D rb;
    private bool isSlamming;
    private bool hasKilled;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
        topPosition = transform.position;
        bottomPosition = topPosition + Vector3.down * dropDistance;
    }

    private IEnumerator Start()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        while (true)
        {
            yield return new WaitForSeconds(waitAtTop);

            isSlamming = true;
            yield return MoveToPosition(bottomPosition, slamSpeed);
            isSlamming = false;

            yield return new WaitForSeconds(waitAtBottom);

            yield return MoveToPosition(topPosition, riseSpeed);
        }
    }

    private IEnumerator MoveToPosition(Vector3 target, float moveSpeed)
    {
        while (Vector3.Distance(GetCurrentPosition(), target) > 0.01f)
        {
            Vector3 next = Vector3.MoveTowards(GetCurrentPosition(), target, moveSpeed * Time.fixedDeltaTime);
            if (rb != null)
                rb.MovePosition(next);
            else
                transform.position = next;

            yield return new WaitForFixedUpdate();
        }
    }

    private Vector3 GetCurrentPosition()
    {
        return rb != null ? (Vector3)rb.position : transform.position;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCrush(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCrush(other);
    }

    private void TryCrush(Collider2D other)
    {
        if (hasKilled) return;
        if (onlyKillWhileSlamming && !isSlamming) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

        hasKilled = true;
        SaveSystem.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 top = Application.isPlaying ? topPosition : transform.position;
        Vector3 bottom = top + Vector3.down * dropDistance;
        Gizmos.color = new Color(1f, 0.45f, 0.1f, 1f);
        Gizmos.DrawLine(top, bottom);
        Gizmos.DrawWireCube(bottom, Vector3.one * 0.4f);
    }
}
