using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fast hostile energy projectile fired by Drones, Ceiling Swivel Turrets, and Floor Pop-up Turrets.
/// Kills/reloads on hitting the player and destroys on hitting walls, ground, or standing platforms.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField, Min(1f)] private float speed = 18f;
    [SerializeField, Min(0.1f)] private float maxLifetime = 4f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;
    private Transform owner;
    private float spawnTime;
    private bool hit;

    /// <summary>
    /// Spawns a projectile either from an optional prefab or dynamically using the supplied bullet sprite.
    /// </summary>
    public static EnemyProjectile Spawn(
        EnemyProjectile prefab,
        Sprite fallbackSprite,
        Vector2 origin,
        Vector2 direction,
        float projectileSpeed,
        Transform shooter,
        float scale = 6f)
    {
        EnemyProjectile proj;
        if (prefab != null)
        {
            proj = Instantiate(prefab, origin, Quaternion.identity);
        }
        else
        {
            GameObject go = new GameObject("EnemyProjectile");
            go.transform.position = origin;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = fallbackSprite;
            sr.color = fallbackSprite != null ? Color.white : new Color32(0xFF, 0x8A, 0x1F, 0xFF);
            GadgetUtility.ApplyForegroundSorting(sr, 7);

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.025f;

            proj = go.AddComponent<EnemyProjectile>();
            proj.spriteRenderer = sr;
        }

        proj.Launch(direction, projectileSpeed, shooter);
        return proj;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && spriteRenderer.sortingLayerID == 0)
            GadgetUtility.ApplyForegroundSorting(spriteRenderer, 7);

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null) col.isTrigger = true;
    }

    public void Launch(Vector2 direction, float launchSpeed, Transform shooter)
    {
        owner = shooter;
        speed = launchSpeed > 0f ? launchSpeed : speed;
        spawnTime = Time.time;

        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = dir * speed;
    }

    private void Update()
    {
        if (Time.time - spawnTime >= maxLifetime)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hit || other == null) return;
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) return;

        PlayerShield shield = other.GetComponentInParent<PlayerShield>();
        if (shield != null)
        {
            hit = true;
            shield.AbsorbHit(transform.position, false);
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
        {
            hit = true;
            if (!PlayerShield.TryAbsorbHit(other, transform.position))
                SaveSystem.KillPlayerAndReloadScene();
            Destroy(gameObject);
            return;
        }

        if (other.isTrigger) return;
        if (other.CompareTag("Enemy") || other.GetComponentInParent<EnemyStunHandler>() != null) return;

        // Blocked by solid walls, ground, or standing platforms.
        hit = true;
        Destroy(gameObject);
    }
}
