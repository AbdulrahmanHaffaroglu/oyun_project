using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ElectricFloor : MonoBehaviour
{
    public TileBase onTile;
    public TileBase offTile;

    public float onTime = 2f;
    public float offTime = 2f;
    public float startDelay = 0f;
    public bool startOn = true;

    private Collider2D hitbox;
    private Tilemap tilemap;

    private void Awake()
    {
        hitbox = GetComponent<Collider2D>();
        tilemap = GetComponent<Tilemap>();
    }

    private IEnumerator Start()
    {
        bool isOn = startOn;
        SetState(isOn);

        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            yield return new WaitForSeconds(isOn ? onTime : offTime);
            isOn = !isOn;
            SetState(isOn);
        }
    }

    private void SetState(bool isOn)
    {
        if (isOn) tilemap.SwapTile(offTile, onTile);
        else tilemap.SwapTile(onTile, offTile);

        hitbox.enabled = isOn;
    }
}