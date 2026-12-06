
using UnityEngine;

public class TailController : MonoBehaviour
{
    [Header("Tail Animator")]
    public Animator animator;

    [Header("Current Grab Target")]
    public Transform currentGrabPoint;

    // Animator parameter names
    private readonly string grabTrigger = "Grab";
    private readonly string pullTrigger = "Pull";
    private readonly string releaseTrigger = "Release";
    private readonly string outOfMudTrigger = "OutOfMud";

    // Awake runs once when the object loads.
    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
            Debug.LogError("TailController: No Animator found!");
    }

    // Update runs every frame.
    // Reserved for future animation updates if needed.
    void Update()
    {

    }

    // ---- 1. GRAB OBJECT ----
    // Plays the tail's grabbing animation.
    public void GrabObject()
    {
        if (animator == null) return;

        animator.SetTrigger(grabTrigger);
        Debug.Log("Tail: Grabbing object!");
    }

    // ---- 2. RELEASE OBJECT ----
    // Plays the release animation and clears the current target.
    public void ReleaseObject()
    {
        if (animator == null) return;

        animator.SetTrigger(releaseTrigger);
        currentGrabPoint = null;

        Debug.Log("Tail: Releasing object!");
    }

    // ---- 3. GET STUCK IN MUD ----
    // Plays the tail's pulling animation.
    public void StartMudPull()
    {
        if (animator == null) return;

        animator.SetTrigger(pullTrigger);
        Debug.Log("Tail: Pulling toward mud!");
    }

    // ---- 4. ESCAPE FROM MUD ----
    // Plays the transition out of the mud-stuck animation.
    public void EscapeMud()
    {
        if (animator == null) return;

        animator.SetTrigger(outOfMudTrigger);
        currentGrabPoint = null;

        Debug.Log("Tail: Escaped from mud!");
    }

    // ---- FUTURE TAIL MECHANICS ----
    // Add additional tail actions here when needed.
    // Examples:
    // - Pulling the cat in the opposite direction.
    // - Flicking treats away.
    // - Taunting nearby dogs.
    // - Grabbing other environmental objects.
}
