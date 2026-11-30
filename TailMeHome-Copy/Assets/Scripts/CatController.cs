
using UnityEngine;

// Optional safety net: Unity adds these components
// automatically if they are missing.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(CatStats))]
public class CatController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 20f;
    public float turnSpeed = 720f;
    public float gravity = -20f;
    public float sprintMultiplier = 1.6f;

    [Header("Tail Hindrances")]
    public float mudSpeedMultiplier = 0.5f;
    public float mudStaminaDrainMultiplier = 1.6f;
    public bool isMudStuck = false;
    public bool isMovementLocked = false;

    // Private variables.
    CharacterController controller;
    Animator animator;
    float verticalVelocity;
    CatStats stats;
    bool wasSprinting;

    // Awake runs once when the object loads.
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<CatStats>();
        animator = GetComponentInChildren<Animator>();
    }

    // Update runs every frame.
    void Update()
    {
        // ---- 1. READ INPUT ----
        Vector2 input = CatInput.Move;

        Vector3 dir = new Vector3(input.x, 0f, input.y);

        // ---- 2. MOVEMENT LOCK ----
        if (isMovementLocked)
        {
            dir = Vector3.zero;
        }

        // ---- 3. TURN TO FACE MOVEMENT DIRECTION ----
        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // ---- 4. SPRINT AND STAMINA ----
        bool wantsToSprint = dir.sqrMagnitude > 0.01f
                             && CatInput.Sprint
                             && !stats.isExhausted;

        if (wantsToSprint)
        {
            float staminaMultiplier = isMudStuck
                ? mudStaminaDrainMultiplier
                : 1f;

            stats.DrainStamina(staminaMultiplier);
        }
        else
        {
            stats.RegenStamina();
        }

        if (wantsToSprint != wasSprinting)
        {
            Debug.Log(wantsToSprint
                ? "Stamina DRAINING (sprinting)"
                : "Stamina REGENERATING");

            wasSprinting = wantsToSprint;
        }

        // ---- 5. CALCULATE MOVEMENT SPEED ----
        float speed = wantsToSprint
            ? walkSpeed * sprintMultiplier
            : walkSpeed;

        // Mud slows the cat down.
        if (isMudStuck)
        {
            speed *= mudSpeedMultiplier;
        }

        Vector3 velocity = dir * speed;

        // ---- 6. ANIMATION ----
        float animationSpeed = 0f;

        if (dir.sqrMagnitude > 0.01f)
        {
            animationSpeed = wantsToSprint ? 1f : 0.5f;
        }

        if (animator != null)
        {
            animator.SetFloat(
                "Speed",
                animationSpeed,
                0.1f,
                Time.deltaTime
            );
        }

        // ---- 7. GRAVITY ----
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        // ---- 8. ACTUALLY MOVE ----
        controller.Move(velocity * Time.deltaTime);
    }

    // ---- 9. MOVEMENT LOCK ----
    // Called by hindrance scripts to immobilize or release the cat.
    public void SetMovementLocked(bool locked)
    {
        isMovementLocked = locked;

        Debug.Log(locked
            ? "Cat movement locked!"
            : "Cat movement restored!");
    }

    // ---- 10. MUD HINDRANCE ----
    // Called by MudHindrance when the tail gets stuck or escapes.
    public void SetMudStuck(bool stuck)
    {
        isMudStuck = stuck;

        Debug.Log(stuck
            ? "Cat slowed down! Tail is stuck in mud."
            : "Cat movement restored! Tail escaped the mud.");
    }
}
