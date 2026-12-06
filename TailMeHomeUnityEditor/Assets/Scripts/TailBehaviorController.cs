
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class TailBehaviorController : MonoBehaviour
{
    [Header("Required References")]
    public CatStats stats;
    public TailDetector tailDetector;
    public TailController tailController;
    public CatController catController;
    public MudHindrance mudHindrance;
    public LamppostSnare lamppostSnare;
    public TailTaunt tailTaunt;

    [Header("Event Warning")]
    public TailEventIndicator eventIndicator;
    public float eventWarningDuration = 0.8f;

    [Header("Behavior Settings")]
    [Range(0f, 1f)]
    public float behaviorChance = 0.25f;

    public float behaviorCheckInterval = 5f;
    public float behaviorCooldown = 8f;

    private float nextBehaviorCheck;
    private float nextBehaviorTime;
    private Coroutine eventWarningRoutine;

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

        if (lamppostSnare == null)
            lamppostSnare = GetComponent<LamppostSnare>();

        if (tailTaunt == null)
            tailTaunt = GetComponent<TailTaunt>();

        if (eventIndicator == null)
            eventIndicator = FindFirstObjectByType<TailEventIndicator>();
    }

    private void OnDisable()
    {
        if (eventWarningRoutine != null)
        {
            StopCoroutine(eventWarningRoutine);
            eventWarningRoutine = null;
        }

        if (eventIndicator != null)
            eventIndicator.Hide();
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

        // Hold off on choosing another event while its warning is visible.
        if (eventWarningRoutine != null)
            return;

        // Don't start another event while a mud event or lamppost snare
        // is in progress (hooked, dragging, or stuck/snared).
        if (mudHindrance != null && mudHindrance.IsActive)
            return;

        if (lamppostSnare != null && lamppostSnare.IsActive)
            return;

        // Don't start another event while the tail is flicking a treat
        // (it would interrupt the flick's Grab/Release animation).
        if (TreatFlick.IsFlicking)
            return;

        // Don't start another event while the tail is winding up a taunt.
        if (tailTaunt != null && tailTaunt.IsActive)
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

        // TEMP: gate raised to 100 for testing while hunger is frozen at the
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

        // Choose a target: nearer targets get a better chance, so
        // whichever type is closest (mud vs. pole) usually wins the roll.
        TailInteractable chosenTarget =
            PickTargetByProximity(availableTargets);

        // Give the player a brief warning before the selected behavior starts.
        eventWarningRoutine = StartCoroutine(
            WarnThenPerformBehavior(chosenTarget)
        );
    }

    private IEnumerator WarnThenPerformBehavior(TailInteractable target)
    {
        if (eventIndicator != null)
        {
            eventIndicator.Show();
            yield return new WaitForSeconds(
                Mathf.Max(0f, eventWarningDuration)
            );
            eventIndicator.Hide();
        }
        else
        {
            // Yield once so the routine handle is assigned before it ends.
            yield return null;
        }

        eventWarningRoutine = null;

        if (target != null)
            PerformBehavior(target);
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

                if (lamppostSnare != null)
                    lamppostSnare.StartSnare(target);
                else
                    Debug.LogWarning(
                        "TailBehaviorController: No LamppostSnare assigned!"
                    );

                break;

            case TailTargetType.Dog:

                if (tailTaunt != null)
                    tailTaunt.StartTaunt(target);
                else
                    Debug.LogWarning(
                        "TailBehaviorController: No TailTaunt assigned!"
                    );

                break;
        }

        Debug.Log(
            "Tail autonomously chose: " + target.targetType
        );
    }

    // ---- 3. PICK TARGET BY PROXIMITY ----
    // Weighted random: the closer a target is, the likelier the tail
    // picks it. Equal distances = fair 50/50 between types.
    TailInteractable PickTargetByProximity(List<TailInteractable> targets)
    {
        float totalWeight = 0f;

        foreach (TailInteractable target in targets)
            totalWeight += GetTargetWeight(target);

        float roll = Random.value * totalWeight;

        foreach (TailInteractable target in targets)
        {
            roll -= GetTargetWeight(target);

            if (roll <= 0f)
                return target;
        }

        // Fallback in case of float rounding — should never hit.
        return targets[targets.Count - 1];
    }

    // Weight = 1 / (1 + distance): ~1 up close, ~0.06 at range 15.
    float GetTargetWeight(TailInteractable target)
    {
        float distance = Vector3.Distance(
            tailDetector.transform.position,
            target.GetGrabPosition()
        );

        return 1f / (1f + distance);
    }
}
