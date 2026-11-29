using UnityEngine;

// Optional safety net: Unity adds these components to this object
// automatically if they are missing. You can delete these lines if you prefer
// to add the components yourself.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(CatStats))]
public class CatController : MonoBehaviour
{
    // "public" variables show up in the Inspector so you can tweak them
    // without editing code.
    [Header("Movement")]
    public float walkSpeed = 10f;     // units per second
    public float turnSpeed = 720f;   // degrees per second
    public float gravity = -20f;     // negative = pulls downward
    public float sprintMultiplier = 1.6f; // how much faster we move when sprinting

    // Private variables: only this script can see them.
    CharacterController controller;  // reference to the component on this object
    float verticalVelocity;          // how fast we're currently moving up/down
    CatStats stats;                  // reference to the cat's stats
    bool wasSprinting;               // whether we were sprinting last frame

    // Awake runs once when the object loads. We use it to grab references.
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<CatStats>();
    }

    // Update runs every frame.
    void Update()
    {
        // ---- 1. READ INPUT ----
        // CatInput.Move gives x = A/D and y = W/S, each from -1 to 1.
        Vector2 input = CatInput.Move;

        // Convert 2D keyboard input into 3D world direction.
        // Our floor lies flat on X and Z, so keyboard "up" goes into Z.
        Vector3 dir = new Vector3(input.x, 0f, input.y);

        // ---- 2. TURN TO FACE THE DIRECTION WE'RE WALKING ----
        // Only turn if a key is actually pressed (otherwise dir is zero).
        if (dir.sqrMagnitude > 0.01f)
        {
            // The rotation that would point the cat along 'dir'.
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);

            // Rotate toward it by at most (turnSpeed * time of this frame) degrees.
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // ---- 3. SPRINT AND STAMINA ----
        // We sprint only if: we're moving AND Shift is held AND we're not exhausted.
        bool wantsToSprint = dir.sqrMagnitude > 0.01f
                             && CatInput.Sprint
                             && !stats.isExhausted;

        // Sprinting drains stamina; anything else refills it.
        if (wantsToSprint) stats.DrainStamina();
        else stats.RegenStamina();

        // Debug log: only prints when the state CHANGES, so the Console isn't flooded.
        if (wantsToSprint != wasSprinting)
        {
            Debug.Log(wantsToSprint ? "Stamina DRAINING (sprinting)" : "Stamina REGENERATING");
            wasSprinting = wantsToSprint;
        }

        float speed = wantsToSprint ? walkSpeed * sprintMultiplier : walkSpeed;
        Vector3 velocity = dir * speed;

        // ---- 4. GRAVITY ----
        // If standing on the ground, reset falling speed to a small push down.
        // (This keeps isGrounded detecting the floor reliably.)
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // Falling speeds up over time.
        verticalVelocity += gravity * Time.deltaTime;
        velocity.y = verticalVelocity;

        // ---- 5. ACTUALLY MOVE ----
        // Multiply by deltaTime so speed is the same on any computer.
        controller.Move(velocity * Time.deltaTime);
    }
}