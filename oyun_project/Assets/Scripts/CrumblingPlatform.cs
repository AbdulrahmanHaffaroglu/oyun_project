using System.Collections;
using UnityEngine;

public class CrumblingPlatform : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float breakDelay = 0.75f;
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private float shakeAmount = 0.06f;

    [Header("Visuals (Optional)")]
    [SerializeField] private SpriteRenderer[] tileRenderers;
    [SerializeField] private Sprite[] intactSprites;
    [SerializeField] private Sprite[] crackedSprites;

    private Collider2D platformCollider;
    private Vector3 startPosition;
    private bool isBreaking;

    private void Awake()
    {
        platformCollider = GetComponent<Collider2D>();
        startPosition = transform.position;
        SetSprites(intactSprites);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBreaking) return;
        if (!collision.collider.CompareTag("Player") && collision.collider.GetComponent<PlayerMovement>() == null) return;
        if (collision.transform.position.y < transform.position.y) return;

        StartCoroutine(BreakAndRespawn());
    }

    private IEnumerator BreakAndRespawn()
    {
        isBreaking = true;
        SetSprites(crackedSprites);

        float elapsed = 0f;
        while (elapsed < breakDelay)
        {
            Vector2 jitter = Random.insideUnitCircle * shakeAmount;
            transform.position = startPosition + (Vector3)jitter;
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = startPosition;
        SetPlatformVisible(false);

        if (respawnDelay > 0f)
        {
            yield return new WaitForSeconds(respawnDelay);
            SetSprites(intactSprites);
            SetPlatformVisible(true);
            isBreaking = false;
        }
    }

    private void SetPlatformVisible(bool visible)
    {
        if (platformCollider != null)
            platformCollider.enabled = visible;

        if (tileRenderers == null) return;
        for (int i = 0; i < tileRenderers.Length; i++)
        {
            if (tileRenderers[i] != null)
                tileRenderers[i].enabled = visible;
        }
    }

    private void SetSprites(Sprite[] sprites)
    {
        if (tileRenderers == null || sprites == null) return;
        int count = Mathf.Min(tileRenderers.Length, sprites.Length);
        for (int i = 0; i < count; i++)
        {
            if (tileRenderers[i] != null && sprites[i] != null)
                tileRenderers[i].sprite = sprites[i];
        }
    }
}
