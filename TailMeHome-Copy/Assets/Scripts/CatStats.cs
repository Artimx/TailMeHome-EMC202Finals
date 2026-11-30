
using UnityEngine;

public class CatStats : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float drainPerSecond = 25f;
    public float regenPerSecond = 15f;
    public float recoverThreshold = 25f;

    [Header("Hunger")]
    public float maxHunger = 100f;
    public float hungerDrainPerSecond = 1f;

    [Header("Current Stats")]
    public float health;
    public float stamina;
    public float hunger;
    public bool isExhausted;

    // Initialize all stats when the player loads.
    void Awake()
    {
        health = maxHealth;
        stamina = maxStamina;
        hunger = maxHunger;

        Debug.Log("CatStats loaded");
    }

    void Update()
    {
        // Hunger gradually decreases over time.
        hunger = Mathf.Max(
            0f,
            hunger - hungerDrainPerSecond * Time.deltaTime
        );
    }

    // ---- 1. HEALTH ----

    // Reduces health when the cat takes damage.
    public void TakeDamage(float amount)
    {
        health = Mathf.Max(
            0f,
            health - amount
        );
    }

    // ---- 2. STAMINA ----

    // Drains stamina using an optional multiplier.
    public void DrainStamina(float multiplier = 1f)
    {
        stamina = Mathf.Max(
            0f,
            stamina - (drainPerSecond * multiplier) * Time.deltaTime
        );

        if (stamina <= 0f && !isExhausted)
        {
            isExhausted = true;
            Debug.Log("EXHAUSTED! Can't sprint until stamina recovers.");
        }
    }

    // Regenerates stamina when the cat isn't sprinting.
    public void RegenStamina()
    {
        stamina = Mathf.Min(
            maxStamina,
            stamina + regenPerSecond * Time.deltaTime
        );

        if (isExhausted && stamina >= recoverThreshold)
        {
            isExhausted = false;
            Debug.Log("Recovered! Sprint is available again.");
        }
    }

    // ---- 3. HUNGER ----

    // Restores hunger when the cat eats a treat.
    public void RestoreHunger(float amount)
    {
        hunger = Mathf.Clamp(
            hunger + amount,
            0f,
            maxHunger
        );
    }
}
