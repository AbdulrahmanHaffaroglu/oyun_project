using System.Collections.Generic;
using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private Vector2 moveOffset = new Vector2(4f, 0f);
    [SerializeField] private float speed = 3f;
    [SerializeField] private float waitTime = 0.5f;
    [SerializeField] private bool isActive = true;

    private Vector3 pointA;
    private Vector3 pointB;
    private Vector3 targetPoint;
    private float waitTimer;

    private Rigidbody2D rb;
    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        pointA = transform.position;
        pointB = pointA + (Vector3)moveOffset;
        targetPoint = pointB;
    }

    private void FixedUpdate()
    {
        if (!isActive) return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector3 currentPos = rb != null ? (Vector3)rb.position : transform.position;
        Vector3 nextPos = Vector3.MoveTowards(currentPos, targetPoint, speed * Time.fixedDeltaTime);
        Vector2 delta = nextPos - currentPos;

        if (rb != null)
            rb.MovePosition(nextPos);
        else
            transform.position = nextPos;

        MoveRiders(delta);

        if (Vector3.Distance(nextPos, targetPoint) < 0.01f)
        {
            targetPoint = targetPoint == pointB ? pointA : pointB;
            waitTimer = waitTime;
        }
    }

    public void SetActive(bool active)
    {
        isActive = active;
    }

    private void MoveRiders(Vector2 delta)
    {
        if (delta.sqrMagnitude <= 0f) return;

        // Carry horizontally always; carry downward when descending (MovePosition pushes riders upward naturally)
        Vector2 riderOffset = new Vector2(delta.x, delta.y < 0f ? delta.y : 0f);
        if (riderOffset.sqrMagnitude <= 0f) return;

        foreach (Rigidbody2D rider in riders)
        {
            if (rider != null)
                rider.position += riderOffset;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryAddRider(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryAddRider(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.rigidbody != null)
            riders.Remove(collision.rigidbody);
    }

    private void TryAddRider(Collision2D collision)
    {
        if (collision.rigidbody == null) return;
        if (collision.rigidbody.bodyType != RigidbodyType2D.Dynamic) return;

        if (collision.transform.position.y > transform.position.y)
            riders.Add(collision.rigidbody);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 start = Application.isPlaying ? pointA : transform.position;
        Vector3 end = Application.isPlaying ? pointB : transform.position + (Vector3)moveOffset;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(start, 0.15f);
        Gizmos.DrawWireSphere(end, 0.15f);
    }
}
