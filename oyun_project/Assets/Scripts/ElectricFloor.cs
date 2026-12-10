using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class ElectricFloor : MonoBehaviour
{
    public TileBase onTile;
    public TileBase offTile;

    public float onTime = 2f;
    public float offTime = 2f;
    public float startDelay = 0f;
    public bool startOn = true;

    [Tooltip("Keep checked for Electric Floors (walkable when off). Uncheck for Lasers (pass-through when off).")]
    public bool solidWhenOff = true;

    private Collider2D hitbox;
    private Tilemap tilemap;
    private bool isOn;
    private bool playerTouching;
    private bool hasKilled;
    private float disabledUntil;

    private void Awake()
    {
        hitbox = GetComponent<Collider2D>();
        tilemap = GetComponent<Tilemap>();
    }

    private IEnumerator Start()
    {
        isOn = startOn;
        SetState(isOn);

        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            if (Time.time < disabledUntil)
            {
                if (isOn) SetState(false);
                yield return null;
                continue;
            }

            yield return new WaitForSeconds(isOn ? onTime : offTime);
            if (Time.time < disabledUntil) continue;

            isOn = !isOn;
            SetState(isOn);
        }
    }

    public void DisableTemporarily(float duration)
    {
        if (duration <= 0f) return;

        disabledUntil = Mathf.Max(disabledUntil, Time.time + duration);
        SetState(false);
    }

    private void SetState(bool active)
    {
        isOn = active;

        if (isOn) tilemap.SwapTile(offTile, onTile);
        else tilemap.SwapTile(onTile, offTile);

        if (hitbox != null)
        {
            hitbox.enabled = solidWhenOff || isOn;
        }

        if (!isOn && !solidWhenOff)
        {
            playerTouching = false;
        }

        if (isOn && playerTouching)
        {
            KillPlayer();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleTouchEnter(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleTouchStay(collision.collider);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        HandleTouchExit(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleTouchEnter(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandleTouchStay(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        HandleTouchExit(other);
    }

    private void HandleTouchEnter(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        playerTouching = true;
        if (isOn) KillPlayer();
    }

    private void HandleTouchStay(Collider2D other)
    {
        if (!isOn || !IsPlayer(other)) return;
        KillPlayer();
    }

    private void HandleTouchExit(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        playerTouching = false;
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null;
    }

    private void KillPlayer()
    {
        if (hasKilled) return;
        hasKilled = true;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
#if UNITY_EDITOR
        else
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                activeScene.path,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
        }
#endif
    }
}
