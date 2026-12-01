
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
    public bool isSnared = false;

    // Private variables.
    CharacterController controller;
    Animator animator;
    float verticalVelocity;
    CatStats stats;
    bool wasSprinting;
    bool isDragging;
    Vector3 dragTarget;
    float dragSpeed;
    float dragResistance;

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

        // The tail is wrapped around a lamppost — the cat is rooted.
        if (isSnared)
        {
            input = Vector2.zero;
        }

        Vector3 dir = new Vector3(input.x, 0f, input.y);

        // ---- 2. TURN TO FACE MOVEMENT DIRECTION ----
        if (isDragging)
        {
            // Tail-first: the cat faces away from the pole while reeled in.
            Vector3 away = transform.position - dragTarget;
            away.y = 0f;

            if (away.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(away, Vector3.up);

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, target, turnSpeed * Time.deltaTime);
            }
        }
        else if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // ---- 3. SPRINT AND STAMINA ----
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

        // ---- 4. CALCULATE MOVEMENT SPEED ----
        float speed = wantsToSprint
            ? walkSpeed * sprintMultiplier
            : walkSpeed;

        // Mud slows the cat down.
        if (isMudStuck)
        {
            speed *= mudSpeedMultiplier;
        }

        Vector3 velocity = dir * speed;

        // ---- 4b. TAIL DRAG ----
        // The tail reels the cat toward its target. The player's input
        // (walk or sprint) fights the pull but can never fully beat it.
        if (isDragging)
        {
            Vector3 pull = dragTarget - transform.position;
            pull.y = 0f;

            if (pull.sqrMagnitude > 0.01f)
            {
                Vector3 pullDir = pull.normalized;
                Vector3 fightVelocity = dir * speed * dragResistance;

                velocity = pullDir * dragSpeed + fightVelocity;
            }
        }

        // ---- 5. ANIMATION ----
        float animationSpeed = 0f;

        if (isDragging)
        {
            animationSpeed = 0.5f;   // sliding along, tail taut
        }
        else if (dir.sqrMagnitude > 0.01f)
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

        // ---- 6. GRAVITY ----
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        // ---- 7. ACTUALLY MOVE ----
        controller.Move(velocity * Time.deltaTime);
    }

    // ---- 8. MUD HINDRANCE ----
    // Called by MudHindrance when the tail gets stuck or escapes.
    public void SetMudStuck(bool stuck)
    {
        isMudStuck = stuck;

        Debug.Log(stuck
            ? "Cat slowed down! Tail is stuck in mud."
            : "Cat movement restored! Tail escaped the mud.");
    }

    // ---- 9. LAMPPOST SNARE ----
    // Called by LamppostSnare when the tail grabs or releases a pole.
    public void SetSnared(bool snared)
    {
        isSnared = snared;

        Debug.Log(snared
            ? "Cat is rooted in place! Tail grabbed a lamppost."
            : "Cat can move again! Tail let go of the lamppost.");
    }

    // ---- 10. TAIL DRAG ----
    // Called by LamppostSnare to start/stop reeling the cat toward a pole.
    public void StartDrag(Vector3 target, float speed, float resistance)
    {
        isDragging = true;
        dragTarget = target;
        dragSpeed = speed;
        dragResistance = resistance;

        Debug.Log("Cat is being reeled in by the tail!");
    }

    public void StopDrag()
    {
        if (!isDragging)
            return;

        isDragging = false;
        Debug.Log("Cat stopped being dragged by the tail.");
    }
}
