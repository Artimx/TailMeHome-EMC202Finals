
using UnityEngine;

// Hostile dog NPC: stands at its post until the tail taunts it, then
// chases the cat, bites on contact, and finally returns home.
public class DogNPC : MonoBehaviour
{
    // The phases of a dog's life, in order.
    public enum DogState { Idle, Chasing, Returning }

    public float moveSpeed = 26f;

    public float turnSpeed = 540f;

    public float chaseDuration = 6f;

    public float arriveDistance = 1f;

    public float biteRange = 12f;

    public float biteDamage = 10f;

    public float biteCooldown = 1f;

    public float tiltAngle = 5f;

    public float gravity = 20f;

    [Tooltip("Small extra gap beyond the two CharacterController radii.")]
    public float contactPadding = 0.05f;

    [Tooltip("Maximum raised edge the dog can step onto while chasing or returning.")]
    public float roadStepOffset = 0.75f;

    public Transform visual;

    [Header("Audio")]
    [SerializeField] private SFXPlayer sfxPlayer;

    // Read by nothing yet, but handy in the Inspector while tuning.
    public DogState State { get; private set; } = DogState.Idle;

    private CatController cat;
    private CatStats catStats;
    private CharacterController catCharacterController;
    private CharacterController cc;

    // Where the dog was placed — it returns here after every chase.
    private Vector3 postPosition;
    private Quaternion postRotation;

    private float chaseEndTime;
    private float nextBiteTime;
    private float verticalVelocity;

    // The model's resting local position/rotation.
    private Vector3 visualBaseLocalPos;
    private Quaternion visualBaseLocalRot;

    // Awake runs once when the object loads.
    void Awake()
    {
        cc = GetComponent<CharacterController>();

        if (cc != null)
            cc.stepOffset = Mathf.Clamp(roadStepOffset, 0f, cc.height);

        if (sfxPlayer == null)
            sfxPlayer = FindFirstObjectByType<SFXPlayer>();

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
                " — run tilt disabled."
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

                MoveToward(cat.transform.position, GetCatContactDistance());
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
        catCharacterController = catController.GetComponent<CharacterController>();

        if (catStats == null)
            catStats = cat.GetComponentInParent<CatStats>();

        State = DogState.Chasing;
        chaseEndTime = Time.time + chaseDuration;

        if (sfxPlayer != null)
            sfxPlayer.PlayDogBark();

        // The first bite can land immediately — the dog is provoked.
        nextBiteTime = Time.time;

        Debug.Log(name + ": CHASE! The taunted dog is coming for the cat!");
    }

    // ---- 2. MOVEMENT ----
    // Points the dog at `target` and moves it forward once facing it.
    // Returns the horizontal distance remaining to the target boundary.
    float MoveToward(Vector3 target, float stopDistance = 0f)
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

        float remainingDistance = Mathf.Max(0f, distance - stopDistance);
        Vector3 motion = Vector3.zero;

        if (facing && remainingDistance > 0.01f)
        {
            // Stop at the target boundary instead of moving into its center.
            float step = Mathf.Min(moveSpeed * Time.deltaTime, remainingDistance);
            motion = to.normalized * step;
        }

        motion.y = verticalVelocity * Time.deltaTime;
        cc.Move(motion);

        // Distance AFTER the move, so the caller sees progress at once.
        Vector3 after = target - transform.position;
        after.y = 0f;
        return Mathf.Max(0f, after.magnitude - stopDistance);
    }

    float GetCatContactDistance()
    {
        if (cc == null || catCharacterController == null)
            return Mathf.Max(0f, contactPadding);

        return GetWorldRadius(cc) + GetWorldRadius(catCharacterController)
            + Mathf.Max(0f, contactPadding);
    }

    float GetWorldRadius(CharacterController characterController)
    {
        Vector3 scale = characterController.transform.lossyScale;
        float horizontalScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        return characterController.radius * horizontalScale;
    }

    // ---- 3. BITE ----
    // Distance-based (same pattern as TreatFlick): one hit per cooldown
    // while the cat is within biteRange or the two controllers touch.
    void TryBite()
    {
        if (catStats == null || Time.time < nextBiteTime)
            return;

        Vector3 dogCenter = cc != null ? cc.bounds.center : transform.position;
        Vector3 catCenter = catCharacterController != null
            ? catCharacterController.bounds.center
            : cat.transform.position;

        Vector3 toCat = catCenter - dogCenter;
        toCat.y = 0f;

        float biteDistance = Mathf.Max(biteRange, GetCatContactDistance());
        if (toCat.magnitude > biteDistance)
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

        if (sfxPlayer != null)
            sfxPlayer.StopDogBark();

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
    // The stand-in for a run animation: a forward lean on the model only.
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

        // Keep the model at its resting height so its legs stay above ground.
        visual.localPosition = visualBaseLocalPos;
        visual.localRotation =
            visualBaseLocalRot * Quaternion.Euler(tiltAngle, 0f, 0f);
    }
}
