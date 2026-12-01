
using UnityEngine;

// Lamppost Snare: the tail hooks a pole, reels the cat in tail-first,
// then roots it in place until it lets go.
// Structure mirrors MudHindrance — see docs/MECHANICS_STATUS.md section 4.
public class LamppostSnare : MonoBehaviour
{
    // The three phases of a snare, in order.
    public enum SnareState { Idle, Hooked, Dragging, Snared }

    [Header("Required References")]
    public CatController catController;
    public TailController tailController;

    [Header("Snare Settings")]
    [Tooltip("Wind-up after the grab, before the tail starts reeling (seconds).")]
    public float hookDuration = 0.5f;

    [Tooltip("How fast the tail pulls the cat toward the pole (units/sec).")]
    public float dragSpeed = 14f;

    [Tooltip("How much of the cat's walk/sprint speed fights the drag (0 = none, 1 = full).")]
    [Range(0f, 1f)]
    public float dragResistance = 0.35f;

    [Tooltip("Horizontal distance from the grab point where the cat gets rooted. Must be larger than the cat's controller radius (6.3) + the pole's collider radius, or the drag will time out.")]
    public float snareDistance = 10f;

    [Tooltip("Safety net: force the snare if the drag takes longer than this (seconds).")]
    public float maxDragSeconds = 5f;

    // TEMP: simple escape for v1 testing. Step 6 replaces this with the
    // chosen escape condition (wait timer or struggle action).
    [Tooltip("TEMP: seconds rooted until the tail lets go on its own.")]
    public float autoReleaseSeconds = 4f;

    [Header("Current Snare Target")]
    public TailInteractable currentPole;

    // Read by TailBehaviorController so it won't start new events.
    // True during ANY phase (hooked, dragging, or rooted).
    public bool IsActive { get; private set; }

    // Current phase — useful for debugging and the step-6 escape action.
    public SnareState State { get; private set; } = SnareState.Idle;

    private float phaseStartTime;
    private bool isRooted;

    // Awake runs once when the object loads.
    void Awake()
    {
        if (catController == null)
            catController = GetComponentInParent<CatController>();

        if (tailController == null)
            tailController = GetComponent<TailController>();
    }

    // Update runs every frame.
    void Update()
    {
        if (State == SnareState.Idle)
            return;

        // If the pole disappeared somehow, abort the whole snare.
        if (currentPole == null)
        {
            ReleaseSnare();
            return;
        }

        switch (State)
        {
            case SnareState.Hooked:
                // Wind-up: the cat is still free to run — this is the
                // player's chance to react before the reel-in starts.
                if (Time.time - phaseStartTime >= hookDuration)
                    BeginDrag();
                break;

            case SnareState.Dragging:
                CheckDragProgress();
                break;

            case SnareState.Snared:
                CheckAutoRelease();
                break;
        }
    }

    // ---- 1. HOOK ----
    // Called when the tail autonomously chooses a lamppost. The grab
    // animation plays now; the cat is rooted only after the drag.
    public void StartSnare(TailInteractable pole)
    {
        if (pole == null || IsActive)
            return;

        currentPole = pole;
        IsActive = true;
        State = SnareState.Hooked;
        phaseStartTime = Time.time;

        if (tailController != null)
        {
            tailController.GrabObject();
        }

        Debug.Log("Lamppost Snare: Tail hooked " + pole.name + "!");
    }

    // ---- 2. DRAG ----
    // Wind-up over: the tail starts reeling the cat in tail-first.
    void BeginDrag()
    {
        State = SnareState.Dragging;
        phaseStartTime = Time.time;

        if (catController != null)
        {
            catController.StartDrag(
                currentPole.GetGrabPosition(),
                dragSpeed,
                dragResistance
            );
        }

        Debug.Log("Lamppost Snare: Tail is reeling the cat in!");
    }

    // Ends the drag once the cat is close enough to be rooted at the pole.
    void CheckDragProgress()
    {
        // Horizontal distance only — the grab point may sit above the ground.
        Vector3 toPole =
            currentPole.GetGrabPosition() - catController.transform.position;
        toPole.y = 0f;

        bool arrived = toPole.magnitude <= snareDistance;
        bool timedOut = Time.time - phaseStartTime >= maxDragSeconds;

        if (arrived || timedOut)
        {
            if (!arrived)
                Debug.LogWarning(
                    "Lamppost Snare: Drag timed out — rooting in place."
                );

            BeginSnare();
        }
    }

    // ---- 3. SNARE (rooted) ----
    // The cat is stuck at the pole. (Pose snap arrives in step 5.)
    void BeginSnare()
    {
        State = SnareState.Snared;
        phaseStartTime = Time.time;

        if (catController != null)
        {
            catController.StopDrag();
            catController.SetSnared(true);
            isRooted = true;
        }

        Debug.Log(
            "Lamppost Snare: Cat is rooted at " + currentPole.name + "!"
        );
    }

    // TEMP v1 escape: the tail lets go after a few seconds.
    void CheckAutoRelease()
    {
        if (Time.time - phaseStartTime >= autoReleaseSeconds)
        {
            ReleaseSnare();
        }
    }

    // ---- 4. RELEASE ----
    // Unwinds whichever phase is active: restores movement and plays the
    // release animation. Safe to call from any phase (step 6's escape
    // action will call this too).
    public void ReleaseSnare()
    {
        if (!IsActive)
            return;

        if (catController != null)
        {
            catController.StopDrag();

            if (isRooted)
            {
                catController.SetSnared(false);
                isRooted = false;
            }
        }

        if (tailController != null)
        {
            tailController.ReleaseObject();
        }

        currentPole = null;
        IsActive = false;
        State = SnareState.Idle;

        Debug.Log("Lamppost Snare: Tail let go!");
    }
}
