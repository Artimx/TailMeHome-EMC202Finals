
using UnityEngine;

// Mud Hindrance: the tail hooks a mud patch, reels the cat in, then
// slows it down until it walks escapeRange away.
// Phase structure mirrors LamppostSnare.
public class MudHindrance : MonoBehaviour
{
    // The phases of a mud event, in order.
    public enum MudState { Idle, Hooked, Dragging, Stuck }

    [Header("Required References")]
    public CatController catController;
    public TailController tailController;
    public SFXPlayer sfxPlayer;

    [Header("Drag Settings")]
    [Tooltip("Wind-up after the grab, before the tail starts reeling (seconds).")]
    public float hookDuration = 0.5f;

    [Tooltip("How fast the tail pulls the cat toward the mud (units/sec).")]
    public float dragSpeed = 14f;

    [Tooltip("How much of the cat's walk/sprint speed fights the drag (0 = none, 1 = full).")]
    [Range(0f, 1f)]
    public float dragResistance = 0.35f;

    [Tooltip("Horizontal distance from the grab point where the cat lands in the mud. Must be larger than the cat's controller radius (6.3) + the mud's half-width, or the drag will time out.")]
    public float arrivalDistance = 12f;

    [Tooltip("Safety net: force the arrival if the drag takes longer than this (seconds).")]
    public float maxDragSeconds = 5f;

    [Header("Mud Settings")]
    [Range(0.1f, 1f)]
    public float movementMultiplier = 0.5f;

    [Tooltip("How far the cat can move from the mud before escaping.")]
    public float escapeRange = 12f;

    [Header("Current Mud Target")]
    public TailInteractable currentMud;

    // Read by TailBehaviorController so it won't start new events.
    // True during ANY phase (hooked, dragging, or stuck).
    public bool IsActive
    {
        get { return State != MudState.Idle; }
    }

    public MudState State { get; private set; } = MudState.Idle;

    private float phaseStartTime;

    // Awake runs once when the object loads.
    void Awake()
    {
        if (catController == null)
            catController = GetComponentInParent<CatController>();

        if (tailController == null)
            tailController = GetComponent<TailController>();

        if (sfxPlayer == null)
            sfxPlayer = FindFirstObjectByType<SFXPlayer>();
    }

    // Update runs every frame.
    void Update()
    {
        if (State == MudState.Idle)
            return;

        // If the mud patch disappeared somehow, abort the whole event.
        if (currentMud == null)
        {
            EscapeMud();
            return;
        }

        switch (State)
        {
            case MudState.Hooked:
                // Wind-up: the cat is still free to run — this is the
                // player's chance to react before the reel-in starts.
                if (Time.time - phaseStartTime >= hookDuration)
                    BeginDrag();
                break;

            case MudState.Dragging:
                CheckDragProgress();
                break;

            case MudState.Stuck:
                CheckMudEscape();
                break;
        }
    }

    // ---- 1. HOOK ----
    // Called when the tail autonomously chooses a mud patch. The pull
    // animation plays now; the cat only gets stuck after the drag.
    public void StartMudHindrance(TailInteractable mud)
    {
        if (mud == null || State != MudState.Idle)
            return;

        currentMud = mud;
        State = MudState.Hooked;
        phaseStartTime = Time.time;

        if (tailController != null)
        {
            tailController.StartMudPull();
        }

        Debug.Log("Mud Hindrance: Tail hooked " + mud.name + "!");
    }

    // ---- 2. DRAG ----
    // Wind-up over: the tail starts reeling the cat into the mud.
    void BeginDrag()
    {
        State = MudState.Dragging;
        phaseStartTime = Time.time;

        if (catController != null)
        {
            catController.StartDrag(
                currentMud.GetGrabPosition(),
                dragSpeed,
                dragResistance
            );
        }

        Debug.Log("Mud Hindrance: Tail is reeling the cat into the mud!");
    }

    // Ends the drag once the cat is close enough to land in the mud.
    void CheckDragProgress()
    {
        // Horizontal distance only — the grab point may sit above the ground.
        Vector3 toMud =
            currentMud.GetGrabPosition() - catController.transform.position;
        toMud.y = 0f;

        bool arrived = toMud.magnitude <= arrivalDistance;
        bool timedOut = Time.time - phaseStartTime >= maxDragSeconds;

        if (arrived || timedOut)
        {
            if (!arrived)
                Debug.LogWarning(
                    "Mud Hindrance: Drag timed out — getting stuck anyway."
                );

            EnterMud();
        }
    }

    // ---- 3. STUCK (the original mud behavior) ----
    // The cat lands in the mud: half speed, faster stamina drain, and it
    // must walk escapeRange away to get out.
    void EnterMud()
    {
        State = MudState.Stuck;

        if (catController != null)
        {
            catController.StopDrag();
            catController.SetMudStuck(true);
            catController.mudSpeedMultiplier = movementMultiplier;
        }

        if (sfxPlayer != null)
        {
            sfxPlayer.StartMudLoop();
        }

        Debug.Log("Mud Hindrance: Cat is stuck in the mud!");
    }

    // Per-frame escape check while stuck.
    void CheckMudEscape()
    {
        float distance = Vector3.Distance(
            catController.transform.position,
            currentMud.GetGrabPosition()
        );

        if (distance >= escapeRange)
        {
            EscapeMud();
        }
    }

    // ---- 4. ESCAPE / CLEANUP ----
    // Restores movement and plays the escape animation. Also called if
    // the mud patch disappears mid-event.
    public void EscapeMud()
    {
        if (State == MudState.Idle)
            return;

        bool wasStuck = State == MudState.Stuck;

        if (catController != null)
        {
            catController.StopDrag();

            if (wasStuck)
            {
                catController.SetMudStuck(false);
            }
        }

        if (wasStuck && tailController != null)
        {
            tailController.EscapeMud();
        }

        if (sfxPlayer != null)
        {
            sfxPlayer.StopMudLoop();
        }

        currentMud = null;
        State = MudState.Idle;

        Debug.Log(wasStuck
            ? "Mud Hindrance: Cat escaped!"
            : "Mud Hindrance: Tail let go!");
    }
}
