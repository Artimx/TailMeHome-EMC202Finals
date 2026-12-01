
using UnityEngine;

// Hostile dog NPC: stands at its post until the tail taunts it, then
// chases the cat, bites on contact, and finally returns home.
//
// The dog model has NO animations, so everything reads through motion:
// a snap-turn to face the cat, a straight charge, and a procedural
// bob/tilt applied to the model in code (see "Run Motion" settings).
public class DogNPC : MonoBehaviour
{
    // The phases of a dog's life, in order.
    public enum DogState { Idle, Chasing, Returning }

    [Header("Movement")]
    [Tooltip("Chase speed. The cat walks 20 / sprints 32 — keep this between those so sprinting escapes but walking doesn't.")]
    public float moveSpeed = 26f;

    [Tooltip("How fast the dog turns to face its target (degrees/second).")]
    public float turnSpeed = 540f;

    [Tooltip("Seconds the dog chases before giving up and going home.")]
    public float chaseDuration = 6f;

    [Tooltip("Distance from the post where the dog stops returning.")]
    public float arriveDistance = 1f;

    [Header("Bite")]
    [Tooltip("Horizontal distance at which bites land. MUST be larger than the cat's controller radius (6.3) + the dog's capsule radius, or the dog bumps the cat out of range before biting.")]
    public float biteRange = 12f;

    [Tooltip("Health lost per bite.")]
    public float biteDamage = 10f;

    [Tooltip("Seconds between bites.")]
    public float biteCooldown = 1f;

    [Header("Run Motion (procedural — the model has no animations)")]
    [Tooltip("How high the model bobs while moving. Set 0 to disable.")]
    public float bobAmount = 0.8f;

    [Tooltip("Bob speed (higher = faster trot).")]
    public float bobFrequency = 10f;

    [Tooltip("Forward lean while moving (degrees). Set 0 to disable.")]
    public float tiltAngle = 5f;

    [Header("Gravity")]
    [Tooltip("Keeps the dog's capsule glued to the ground.")]
    public float gravity = 20f;

    [Header("References (auto-resolved)")]
    [Tooltip("The model to bob — auto-found as the first child with a Renderer. Leave empty to auto-resolve.")]
    public Transform visual;

    // Read by nothing yet, but handy in the Inspector while tuning.
    public DogState State { get; private set; } = DogState.Idle;

    private CatController cat;
    private CatStats catStats;
    private CharacterController cc;

    // Where the dog was placed — it returns here after every chase.
    private Vector3 postPosition;
    private Quaternion postRotation;

    private float chaseEndTime;
    private float nextBiteTime;
    private float verticalVelocity;

    // The model's resting local position/rotation, so the bob can
    // always return to it.
    private Vector3 visualBaseLocalPos;
    private Quaternion visualBaseLocalRot;

    // Awake runs once when the object loads.
    void Awake()
    {
        cc = GetComponent<CharacterController>();

        if (cc == null)
        {
            Debug.LogError(
                "DogNPC: No CharacterController on " + gameObject.name +
                " — it would have no collider (undetectable) and no way " +
                "to move. Add one and fit it to the model. Disabling."
            );
            enabled = false;
            return;
        }

        // Find the model to bob: the first child that has a Renderer
        // somewhere below it. (GrabPoint children have no renderer, so
        // this works regardless of child order.)
        if (visual == null)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);

                if (child.GetComponentInChildren<Renderer>() != null)
                {
                    visual = child;
                    break;
                }
            }
        }

        if (visual == null)
        {
            Debug.Log(
                "DogNPC: No separate visual child found on " + name +
                " — run bob/tilt disabled."
            );
        }
    }

    // Start runs once before the first frame.
    void Start()
    {
        // Remember the post so the dog can always find its way back.
        postPosition = transform.position;
        postRotation = transform.rotation;

        if (visual != null)
        {
            visualBaseLocalPos = visual.localPosition;
            visualBaseLocalRot = visual.localRotation;
        }
    }

    // Update runs every frame.
    void Update()
    {
        switch (State)
        {
            case DogState.Idle:
                ApplyRunMotion(false);
                break;

            case DogState.Chasing:

                // The cat vanished mid-chase — go home.
                if (cat == null)
                {
                    GoHome();
                    break;
                }

                // The burst is over — go home.
                if (Time.time >= chaseEndTime)
                {
                    GoHome();
                    break;
                }

                MoveToward(cat.transform.position);
                ApplyRunMotion(true);
                TryBite();
                break;

            case DogState.Returning:

                float distanceLeft = MoveToward(postPosition);
                ApplyRunMotion(true);

                if (distanceLeft <= arriveDistance)
                    ArriveAtPost();
                break;
        }
    }

    // ---- 1. START TAUNT ----
    // Called by TailTaunt after the tail's flick. Safe to call while
    // already chasing/returning — it just re-aims and refreshes the timer.
    public void StartTaunt(CatController catController)
    {
        if (catController == null)
            return;

        cat = catController;

        if (catStats == null)
            catStats = cat.GetComponentInParent<CatStats>();

        State = DogState.Chasing;
        chaseEndTime = Time.time + chaseDuration;

        // The first bite can land immediately — the dog is provoked.
        nextBiteTime = Time.time;

        Debug.Log(name + ": CHASE! The taunted dog is coming for the cat!");
    }

    // ---- 2. MOVEMENT ----
    // Points the dog at `target` and moves it forward once facing it.
    // Returns the horizontal distance still left to `target`.
    float MoveToward(Vector3 target)
    {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float distance = to.magnitude;

        // Always face the target first...
        if (distance > 0.01f)
        {
            Quaternion desired = Quaternion.LookRotation(to);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                desired,
                turnSpeed * Time.deltaTime
            );
        }

        // Gravity keeps the capsule glued to the ground.
        if (cc.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity -= gravity * Time.deltaTime;

        // ...but only run once roughly facing it: turning in place reads
        // as "the dog commits", and it avoids a sideways slide.
        bool facing = distance <= 0.01f ||
            Quaternion.Angle(
                transform.rotation,
                Quaternion.LookRotation(to)
            ) <= 15f;

        Vector3 motion = Vector3.zero;

        if (facing)
        {
            float step = moveSpeed * Time.deltaTime;

            // Don't overshoot the target when it's closer than one step.
            motion = distance <= step ? to : to.normalized * step;
        }

        motion.y = verticalVelocity * Time.deltaTime;
        cc.Move(motion);

        // Distance AFTER the move, so the caller sees progress at once.
        Vector3 after = target - transform.position;
        after.y = 0f;
        return after.magnitude;
    }

    // ---- 3. BITE ----
    // Distance-based (same pattern as TreatFlick): one hit per cooldown
    // while the cat is within biteRange.
    void TryBite()
    {
        if (catStats == null || Time.time < nextBiteTime)
            return;

        Vector3 toCat = cat.transform.position - transform.position;
        toCat.y = 0f;

        if (toCat.magnitude > biteRange)
            return;

        catStats.TakeDamage(biteDamage);
        nextBiteTime = Time.time + biteCooldown;

        Debug.Log(
            name + " bit the cat! (-" + biteDamage + " HP)"
        );
    }

    // ---- 4. STATE CHANGES ----
    void GoHome()
    {
        // Already heading back — don't log every frame.
        if (State == DogState.Returning)
            return;

        State = DogState.Returning;
        Debug.Log(name + ": gave up and is heading home.");
    }

    void ArriveAtPost()
    {
        // Snap exactly to the placement — no drift over many chases.
        transform.position = postPosition;
        transform.rotation = postRotation;
        verticalVelocity = 0f;

        State = DogState.Idle;
        ApplyRunMotion(false);

        Debug.Log(name + ": back at its post.");
    }

    // ---- 5. PROCEDURAL RUN MOTION ----
    // The stand-in for run animations: a sine bob on the Y axis plus a
    // forward lean, applied to the model only (never to the capsule).
    void ApplyRunMotion(bool moving)
    {
        if (visual == null)
            return;

        if (!moving)
        {
            visual.localPosition = visualBaseLocalPos;
            visual.localRotation = visualBaseLocalRot;
            return;
        }

        float bob = Mathf.Sin(Time.time * bobFrequency) * bobAmount;

        visual.localPosition = visualBaseLocalPos + Vector3.up * bob;
        visual.localRotation =
            visualBaseLocalRot * Quaternion.Euler(tiltAngle, 0f, 0f);
    }
}
