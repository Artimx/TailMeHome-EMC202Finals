
using UnityEngine;

// Treat Flick: the tail swats a cat treat away when the cat gets close.
// The cat must grab the treat during the short window after it lands,
// or sprint in during the wind-up — walking never quite catches it.
//
// Uses distance-based detection (no extra collider needed): attach this
// next to the CatTreat component on the treat itself.
public class TreatFlick : MonoBehaviour
{
    // The phases of a flick, in order.
    public enum FlickState { Idle, WindUp, Flying }

    [Header("Required References")]
    [Tooltip("Found automatically at runtime (the game has one cat).")]
    public CatController catController;

    [Header("Detection Settings")]
    [Tooltip("How close the cat must be to trigger a flick (horizontal distance).")]
    public float flickZoneRadius = 16f;

    [Header("Wind-Up Settings")]
    [Tooltip("Seconds the tail rears back before swatting.")]
    public float windUpDuration = 0.3f;

    [Header("Flick Settings")]
    [Tooltip("How far the treat is swatted, in units.")]
    public float flickDistance = 12f;

    [Tooltip("Seconds the treat spends in the air.")]
    public float flyDuration = 0.4f;

    [Tooltip("How high the treat arcs while flying.")]
    public float arcHeight = 4f;

    [Tooltip("Seconds after the treat lands during which the tail will NOT flick again.")]
    public float flickCooldown = 0.3f;

    [Header("Runtime State")]
    public FlickState state = FlickState.Idle;

    // True while ANY treat is mid-flick.
    public static bool IsFlicking { get; private set; }

    private float windUpEndTime;
    private float cooldownEndTime;
    private float flyStartTime;
    private Vector3 flyStart;
    private Vector3 flyEnd;

    // Cached tail references.
    private TailController tailController;
    private MudHindrance mudHindrance;
    private LamppostSnare lamppostSnare;
    private TailTaunt tailTaunt;
    private TailEventIndicator eventIndicator;

    void Start()
    {
        catController = FindFirstObjectByType<CatController>();

        if (catController == null)
        {
            Debug.LogWarning(
                "TreatFlick: No CatController found on " + name + "! Disabling."
            );
            enabled = false;
            return;
        }

        tailController =
            catController.GetComponentInChildren<TailController>();

        if (tailController != null)
        {
            mudHindrance = tailController.GetComponent<MudHindrance>();
            lamppostSnare = tailController.GetComponent<LamppostSnare>();
            tailTaunt = tailController.GetComponent<TailTaunt>();
        }

        eventIndicator = FindFirstObjectByType<TailEventIndicator>();
    }

    void Update()
    {
        if (catController == null)
            return;

        switch (state)
        {
            case FlickState.Idle:
                CheckForFlick();
                break;

            case FlickState.WindUp:
                UpdateWindUp();
                break;

            case FlickState.Flying:
                UpdateFlying();
                break;
        }
    }

    // ---- 1. IDLE ----
    void CheckForFlick()
    {
        if (IsFlicking)
            return;

        if (Time.time < cooldownEndTime)
            return;

        if (mudHindrance != null && mudHindrance.IsActive)
            return;

        if (lamppostSnare != null && lamppostSnare.IsActive)
            return;

        if (tailTaunt != null && tailTaunt.IsActive)
            return;

        Vector3 toCat =
            catController.transform.position - transform.position;
        toCat.y = 0f;

        if (toCat.magnitude > flickZoneRadius)
            return;

        StartFlick();
    }

    // ---- 2. WIND-UP ----
    void StartFlick()
    {
        state = FlickState.WindUp;
        windUpEndTime = Time.time + windUpDuration;
        IsFlicking = true;

        if (eventIndicator != null)
            eventIndicator.Show();

        if (tailController != null)
            tailController.GrabObject();

        Debug.Log("Treat Flick: Tail is reaching for " + name + "!");
    }

    void UpdateWindUp()
    {
        if (Time.time < windUpEndTime)
            return;

        Vector3 away =
            transform.position - catController.transform.position;
        away.y = 0f;

        if (away == Vector3.zero)
            away = transform.forward;

        flyStart = transform.position;
        flyEnd = flyStart + away.normalized * flickDistance;
        flyStartTime = Time.time;
        state = FlickState.Flying;

        if (eventIndicator != null)
            eventIndicator.Hide();

        if (tailController != null)
            tailController.ReleaseObject();

        Debug.Log("Treat Flick: Tail swatted " + name + " away!");
    }

    // ---- 3. FLYING ----
    void UpdateFlying()
    {
        float duration = Mathf.Max(flyDuration, 0.01f);
        float t = Mathf.Clamp01((Time.time - flyStartTime) / duration);

        Vector3 pos = Vector3.Lerp(flyStart, flyEnd, t);
        pos.y = flyStart.y + arcHeight * 4f * t * (1f - t);

        transform.position = pos;

        if (t < 1f)
            return;

        transform.position = flyEnd;
        state = FlickState.Idle;
        cooldownEndTime = Time.time + flickCooldown;
        IsFlicking = false;

        Debug.Log("Treat Flick: " + name + " landed — grab window open!");
    }

    // ---- 4. CLEANUP ----
    // If the cat eats the treat during wind-up, cancel the flick
    // and release the tail animation immediately.
    void OnDestroy()
    {
        if (eventIndicator != null)
            eventIndicator.Hide();

        if (state == FlickState.WindUp)
        {
            if (tailController != null)
                tailController.ReleaseObject();

            Debug.Log("Treat Flick: Treat eaten during wind-up! Flick cancelled.");
        }

        if (state != FlickState.Idle)
            IsFlicking = false;
    }
}
