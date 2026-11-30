
using UnityEngine;

public class MudHindrance : MonoBehaviour
{
    [Header("Required References")]
    public CatController catController;
    public TailController tailController;

    [Header("Mud Settings")]
    [Range(0.1f, 1f)]
    public float movementMultiplier = 0.5f;

    [Tooltip("How far the cat can move from the mud before escaping.")]
    public float escapeRange = 12f;

    [Header("Current Mud Target")]
    public TailInteractable currentMud;

    private bool isStuck;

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
        CheckMudEscape();
    }

    // ---- 1. START MUD HINDRANCE ----
    // Called when the tail autonomously chooses a mud object.
    public void StartMudHindrance(TailInteractable mud)
    {
        if (mud == null || isStuck)
            return;

        currentMud = mud;
        isStuck = true;

        if (catController != null)
        {
            catController.SetMudStuck(true);
            catController.mudSpeedMultiplier = movementMultiplier;
        }

        if (tailController != null)
        {
            tailController.StartMudPull();
        }

        Debug.Log("Mud Hindrance: Cat is stuck!");
    }

    // ---- 2. CHECK ESCAPE RANGE ----
    // Checks whether the cat has moved far enough away from the mud.
    void CheckMudEscape()
    {
        if (!isStuck || currentMud == null)
            return;

        float distance = Vector3.Distance(
            catController.transform.position,
            currentMud.GetGrabPosition()
        );

        if (distance >= escapeRange)
        {
            EscapeMud();
        }
    }

    // ---- 3. ESCAPE FROM MUD ----
    // Restores normal movement and plays the escape animation.
    void EscapeMud()
    {
        isStuck = false;

        if (catController != null)
        {
            catController.SetMudStuck(false);
        }

        if (tailController != null)
        {
            tailController.EscapeMud();
        }

        currentMud = null;

        Debug.Log("Mud Hindrance: Cat escaped!");
    }
}
