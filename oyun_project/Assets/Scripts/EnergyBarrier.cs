using System.Collections;
using UnityEngine;

public class EnergyBarrier : MonoBehaviour
{
    private Collider2D barrierCollider;
    private SpriteRenderer[] renderers;
    private Coroutine stunRoutine;

    private void Awake()
    {
        barrierCollider = GetComponent<Collider2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void DisableTemporarily(float duration)
    {
        if (duration <= 0f || !gameObject.activeInHierarchy) return;

        if (stunRoutine != null)
            StopCoroutine(stunRoutine);

        stunRoutine = StartCoroutine(StunRoutine(duration));
    }

    private IEnumerator StunRoutine(float duration)
    {
        SetBarrierActive(false);
        yield return new WaitForSeconds(duration);
        SetBarrierActive(true);
        stunRoutine = null;
    }

    private void SetBarrierActive(bool active)
    {
        if (barrierCollider != null)
            barrierCollider.enabled = active;

        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = active;
        }
    }

    [ContextMenu("Test Disable Temporarily (3s)")]
    private void TestDisable()
    {
        DisableTemporarily(3f);
    }
}
