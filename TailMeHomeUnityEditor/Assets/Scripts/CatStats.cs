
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

    [Header("Game Over")]
    [SerializeField] private GameOverController gameOverController;

    private bool isDead = false;

    void Awake()
    {
        health = maxHealth;
        stamina = maxStamina;
        hunger = maxHunger;

        Debug.Log("CatStats loaded");
    }

    void Update()
    {
        hunger = Mathf.Max(
            0f,
            hunger - hungerDrainPerSecond * Time.deltaTime
        );
    }

    // ---- HEALTH ----

    public void TakeDamage(float amount)
    {
        if (isDead)
            return;

        health = Mathf.Max(
            0f,
            health - amount
        );

        Debug.Log("Cat Health: " + health);

        if (health <= 0f)
        {
            isDead = true;

            if (gameOverController != null)
            {
                gameOverController.ShowGameOver();
            }
            else
            {
                Debug.LogError("Game Over Controller is not assigned!");
            }
        }
    }

    // ---- STAMINA ----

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

    // ---- HUNGER ----

    public void RestoreHunger(float amount)
    {
        hunger = Mathf.Clamp(
            hunger + amount,
            0f,
            maxHunger
        );
    }
}
