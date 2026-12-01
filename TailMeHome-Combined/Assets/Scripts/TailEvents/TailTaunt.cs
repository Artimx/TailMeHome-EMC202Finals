
using UnityEngine;

// Tail Taunt: the tail rears back and flicks toward a dog NPC, provoking
// it into charging the cat (design: "taunting dogs into going near the
// player resulting in damaging health").
//
// The tail only starts the trouble — all dog movement and damage lives
// in DogNPC. Structure mirrors LamppostSnare: see docs/MECHANICS_STATUS.md.
public class TailTaunt : MonoBehaviour
{
    // The phases of a taunt, in order.
    public enum TauntState { Idle, WindUp }

    [Header("Required References")]
    public TailController tailController;
    public CatController catController;

    [Header("Taunt Settings")]
    [Tooltip("Seconds the tail rears back (Grab) before the flick that sets the dog off — this is the player's warning.")]
    public float windUpDuration = 0.5f;

    [Header("Current Taunt Target")]
    public TailInteractable currentTarget;

    // Read by TailBehaviorController and TreatFlick so they won't start
    // events while the tail is mid-taunt.
    public bool IsActive
    {
        get { return State != TauntState.Idle; }
    }

    public TauntState State { get; private set; } = TauntState.Idle;

    private float windUpEndTime;
    private DogNPC targetDog;

    // Sibling event handlers — checked so the taunt never overlaps them.
    private MudHindrance mudHindrance;
    private LamppostSnare lamppostSnare;

    // Awake runs once when the object loads.
    void Awake()
    {
        if (tailController == null)
            tailController = GetComponent<TailController>();

        if (catController == null)
            catController = GetComponentInParent<CatController>();
    }

    // Start runs once before the first frame — the sibling event
    // handlers exist by now, so look them up here.
    void Start()
    {
        mudHindrance = GetComponent<MudHindrance>();
        lamppostSnare = GetComponent<LamppostSnare>();
    }

    // Update runs every frame.
    void Update()
    {
        if (State != TauntState.WindUp)
            return;

        if (Time.time < windUpEndTime)
            return;

        // Wind-up over: flick the tail and set the dog off. (If the dog
        // was destroyed during the wind-up, the flick still plays so the
        // tail always returns to idle.)
        if (tailController != null)
            tailController.ReleaseObject();

        if (targetDog != null)
            targetDog.StartTaunt(catController);
        else
            Debug.LogWarning(
                "TailTaunt: Target dog disappeared during wind-up!"
            );

        currentTarget = null;
        targetDog = null;
        State = TauntState.Idle;
    }

    // ---- 1. START TAUNT ----
    // Called by TailBehaviorController when the tail picks a dog.
    public void StartTaunt(TailInteractable target)
    {
        if (target == null || State != TauntState.Idle)
            return;

        // The tail is busy with mud or a lamppost — don't interrupt it.
        if (mudHindrance != null && mudHindrance.IsActive)
            return;

        if (lamppostSnare != null && lamppostSnare.IsActive)
            return;

        if (TreatFlick.IsFlicking)
            return;

        // The dog itself carries the DogNPC component.
        DogNPC dog = target.GetComponentInParent<DogNPC>();

        if (dog == null)
        {
            Debug.LogWarning(
                "TailTaunt: No DogNPC on " + target.name + "! " +
                "Add a DogNPC component to the dog."
            );
            return;
        }

        currentTarget = target;
        targetDog = dog;
        State = TauntState.WindUp;
        windUpEndTime = Time.time + windUpDuration;

        if (tailController != null)
            tailController.GrabObject();

        Debug.Log("Tail Taunt: Tail is taunting " + dog.name + "!");
    }
}
