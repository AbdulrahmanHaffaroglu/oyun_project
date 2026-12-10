using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class XPrimeBossController : MonoBehaviour
{
    [Header("Boss References")]
    [SerializeField] private Transform hologramVisual;
    [SerializeField] private GameObject shieldAuraObject;
    [SerializeField] private GameObject emitterBeamsObject;
    [SerializeField] private ShieldPylon[] shieldPylons;
    [SerializeField] private MasterOverrideTerminal masterOverrideTerminal;
    [SerializeField] private TMP_Text bossStatusText;

    [Header("Hover Motion")]
    [SerializeField] private float floatAmplitude = 0.35f;
    [SerializeField] private float floatSpeed = 2f;

    [Header("Sweeping Laser Attack")]
    [SerializeField] private Transform laserPivot;
    [SerializeField] private GameObject laserWarningObject;
    [SerializeField] private GameObject laserBeamObject;
    [SerializeField] private float sweepStartAngle = -165f;
    [SerializeField] private float sweepEndAngle = -15f;
    [SerializeField] private float warningDuration = 1.2f;
    [SerializeField] private float baseSweepSpeed = 34f;
    [SerializeField] private float attackCooldown = 2.2f;

    [Header("Drone Spawner Hook")]
    [SerializeField] private Transform droneSpawnPoint;
    [SerializeField] private int sweepsPerDroneWave = 2;
    [SerializeField] private UnityEvent onDroneSpawnWave;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip warningSound;
    [SerializeField] private AudioClip laserFireSound;

    private Vector3 hologramStartLocalPos;
    private Coroutine attackLoop;
    private bool isShutdown;
    private int overloadedCount;

    public Transform DroneSpawnPoint => droneSpawnPoint;
    public int OverloadedPylonCount => overloadedCount;

    private void Start()
    {
        if (hologramVisual != null)
            hologramStartLocalPos = hologramVisual.localPosition;

        if (laserWarningObject != null) laserWarningObject.SetActive(false);
        if (laserBeamObject != null) laserBeamObject.SetActive(false);

        UpdateStatusUI();
        attackLoop = StartCoroutine(BossAttackLoop());
    }

    private void Update()
    {
        if (isShutdown || hologramVisual == null) return;

        float yOffset = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        hologramVisual.localPosition = hologramStartLocalPos + new Vector3(0f, yOffset, 0f);
    }

    public void OnPylonOverloaded(ShieldPylon pylon)
    {
        if (isShutdown) return;

        overloadedCount = CountOverloadedPylons();
        UpdateStatusUI();

        int total = shieldPylons != null ? shieldPylons.Length : 0;
        if (total > 0 && overloadedCount >= total)
        {
            if (shieldAuraObject != null)
                shieldAuraObject.SetActive(false);

            if (masterOverrideTerminal != null)
                masterOverrideTerminal.UnlockTerminal();

            GameHUD hud = FindFirstObjectByType<GameHUD>();
            if (hud != null)
                hud.ShowThought("All 3 Shield Cores overloaded! Get to the Master Override Terminal at the top-right!");
        }
    }

    public void ShutdownBoss()
    {
        if (isShutdown) return;
        isShutdown = true;

        if (attackLoop != null)
        {
            StopCoroutine(attackLoop);
            attackLoop = null;
        }

        if (laserWarningObject != null) laserWarningObject.SetActive(false);
        if (laserBeamObject != null) laserBeamObject.SetActive(false);
        if (shieldAuraObject != null) shieldAuraObject.SetActive(false);
        if (emitterBeamsObject != null) emitterBeamsObject.SetActive(false);
        if (hologramVisual != null) hologramVisual.gameObject.SetActive(false);

        if (bossStatusText != null)
        {
            bossStatusText.text = "X-PRIME CORE TERMINATED";
            bossStatusText.color = new Color(0.25f, 0.92f, 0.96f, 1f);
        }
    }

    private IEnumerator BossAttackLoop()
    {
        yield return new WaitForSeconds(1.5f);

        int sweepCount = 0;
        bool leftToRight = true;

        while (!isShutdown)
        {
            float fromAngle = leftToRight ? sweepStartAngle : sweepEndAngle;
            float toAngle = leftToRight ? sweepEndAngle : sweepStartAngle;
            leftToRight = !leftToRight;

            yield return RunLaserSweep(fromAngle, toAngle);

            sweepCount++;
            if (sweepsPerDroneWave > 0 && sweepCount % sweepsPerDroneWave == 0)
            {
                onDroneSpawnWave?.Invoke();
            }

            float phaseCooldown = Mathf.Max(1.0f, attackCooldown - overloadedCount * 0.35f);
            yield return new WaitForSeconds(phaseCooldown);
        }
    }

    private IEnumerator RunLaserSweep(float fromAngle, float toAngle)
    {
        if (laserPivot == null) yield break;

        laserPivot.localRotation = Quaternion.Euler(0f, 0f, fromAngle);

        if (laserWarningObject != null) laserWarningObject.SetActive(true);
        if (warningSound != null) AudioSource.PlayClipAtPoint(warningSound, transform.position, 0.7f);

        yield return new WaitForSeconds(warningDuration);
        if (isShutdown) yield break;

        if (laserWarningObject != null) laserWarningObject.SetActive(false);
        if (laserBeamObject != null) laserBeamObject.SetActive(true);
        if (laserFireSound != null) AudioSource.PlayClipAtPoint(laserFireSound, transform.position, 0.7f);

        float speedMultiplier = 1f + overloadedCount * 0.25f;
        float sweepSpeed = baseSweepSpeed * speedMultiplier;
        float currentAngle = fromAngle;

        while (!isShutdown && Mathf.Abs(currentAngle - toAngle) > 0.5f)
        {
            currentAngle = Mathf.MoveTowards(currentAngle, toAngle, sweepSpeed * Time.deltaTime);
            laserPivot.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
            yield return null;
        }

        if (laserBeamObject != null) laserBeamObject.SetActive(false);
    }

    private int CountOverloadedPylons()
    {
        if (shieldPylons == null) return 0;

        int count = 0;
        for (int i = 0; i < shieldPylons.Length; i++)
        {
            if (shieldPylons[i] != null && shieldPylons[i].IsOverloaded)
                count++;
        }
        return count;
    }

    private void UpdateStatusUI()
    {
        if (bossStatusText == null) return;

        int total = shieldPylons != null ? shieldPylons.Length : 3;
        int remaining = Mathf.Max(0, total - overloadedCount);

        if (remaining > 0)
        {
            bossStatusText.text = $"X-PRIME SHIELD CORES: {remaining} / {total} ACTIVE";
            bossStatusText.color = new Color(1f, 0.52f, 0.22f, 1f);
        }
        else
        {
            bossStatusText.text = "SHIELDS DOWN! USE MASTER OVERRIDE TERMINAL";
            bossStatusText.color = new Color(0.25f, 0.92f, 0.96f, 1f);
        }
    }
}
