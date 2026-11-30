
using System.Collections.Generic;
using UnityEngine;

public class TailBehaviorController : MonoBehaviour
{
    [Header("Required References")]
    public CatStats stats;
    public TailDetector tailDetector;
    public TailController tailController;
    public CatController catController;
    public MudHindrance mudHindrance;

    [Header("Behavior Settings")]
    [Range(0f, 1f)]
    public float behaviorChance = 0.25f;

    public float behaviorCheckInterval = 5f;
    public float behaviorCooldown = 8f;

    private float nextBehaviorCheck;
    private float nextBehaviorTime;

    // Awake runs once when the object loads.
    void Awake()
    {
        if (stats == null)
            stats = GetComponentInParent<CatStats>();

        if (tailDetector == null)
            tailDetector = GetComponentInParent<TailDetector>();

        if (tailController == null)
            tailController = GetComponent<TailController>();

        if (catController == null)
            catController = GetComponentInParent<CatController>();

        if (mudHindrance == null)
            mudHindrance = GetComponent<MudHindrance>();
    }

    // Update runs every frame.
    void Update()
    {
        CheckAutonomousBehavior();
    }

    // ---- 1. CHECK AVAILABLE BEHAVIORS ----
    // Periodically gives the tail a chance to cause trouble.
    void CheckAutonomousBehavior()
    {
        if (stats == null || tailDetector == null ||
            tailController == null)
            return;

        // Don't start another event while stuck in mud.
        if (catController != null && catController.isMudStuck)
            return;

        if (Time.time < nextBehaviorCheck ||
            Time.time < nextBehaviorTime)
            return;

        nextBehaviorCheck = Time.time + behaviorCheckInterval;

        // Determine which behaviors are unlocked by hunger.
        List<TailTargetType> availableBehaviors =
            new List<TailTargetType>();

        if (stats.hunger <= 80f)
            availableBehaviors.Add(TailTargetType.Mud);

        if (stats.hunger <= 60f)
            availableBehaviors.Add(TailTargetType.Lamppost);

        if (stats.hunger <= 40f)
            availableBehaviors.Add(TailTargetType.Dog);

        if (availableBehaviors.Count == 0)
            return;

        // Give the tail a chance to act.
        if (Random.value > behaviorChance)
            return;

        // Find which unlocked behaviors have nearby targets.
        List<TailInteractable> availableTargets =
            new List<TailInteractable>();

        foreach (TailTargetType type in availableBehaviors)
        {
            TailInteractable target =
                tailDetector.GetNearbyTarget(type);

            if (target != null)
                availableTargets.Add(target);
        }

        if (availableTargets.Count == 0)
            return;

        // Randomly choose one available target.
        int randomIndex = Random.Range(
            0, availableTargets.Count
        );

        TailInteractable chosenTarget =
            availableTargets[randomIndex];

        // Start the selected behavior.
        PerformBehavior(chosenTarget);
    }

    // ---- 2. PERFORM SELECTED BEHAVIOR ----
    void PerformBehavior(TailInteractable target)
    {
        if (target == null)
            return;

        tailController.currentGrabPoint =
            target.grabPoint != null
            ? target.grabPoint
            : target.transform;

        nextBehaviorTime = Time.time + behaviorCooldown;

        switch (target.targetType)
        {
            case TailTargetType.Mud:

                if (mudHindrance != null)
                    mudHindrance.StartMudHindrance(target);
                else
                    Debug.LogWarning(
                        "TailBehaviorController: No MudHindrance assigned!"
                    );

                break;

            case TailTargetType.Lamppost:
                tailController.GrabObject();
                break;

            case TailTargetType.Dog:
                tailController.GrabObject();
                break;
        }

        Debug.Log(
            "Tail autonomously chose: " + target.targetType
        );
    }
}
