
using UnityEngine;

public class LamppostHindrance : MonoBehaviour
{
    [Header("Required References")]
    public CatController catController;
    public TailController tailController;

    [Header("Lamppost Settings")]
    public float stuckDuration = 30f;

    [Header("Current Lamppost")]
    public TailInteractable currentLamppost;

    private bool isStuck;
    private float stuckTimer;

    void Awake()
    {
        if (catController == null)
            catController = GetComponentInParent<CatController>();

        if (tailController == null)
            tailController = GetComponent<TailController>();
    }

    void Update()
    {
        CheckStuckTimer();
    }

    // ---- 1. START LAMPPOST HINDRANCE ----
    public void StartLamppostHindrance(TailInteractable lamppost)
    {
        if (lamppost == null || isStuck)
            return;

        currentLamppost = lamppost;
        isStuck = true;
        stuckTimer = stuckDuration;

        if (catController != null)
        {
            catController.SetMovementLocked(true);
        }

        if (tailController != null)
        {
            tailController.GrabObject();
        }

        Debug.Log("Lamppost Hindrance: Tail grabbed a lamppost!");
    }

    // ---- 2. COUNTDOWN ----
    void CheckStuckTimer()
    {
        if (!isStuck)
            return;

        stuckTimer -= Time.deltaTime;

        if (stuckTimer <= 0f)
        {
            EscapeLamppost();
        }
    }

    // ---- 3. RELEASE FROM LAMPPOST ----
    void EscapeLamppost()
    {
        isStuck = false;
        currentLamppost = null;

        if (catController != null)
        {
            catController.SetMovementLocked(false);
        }

        if (tailController != null)
        {
            tailController.ReleaseObject();
        }

        Debug.Log("Lamppost Hindrance: Tail released the lamppost!");
    }
}
