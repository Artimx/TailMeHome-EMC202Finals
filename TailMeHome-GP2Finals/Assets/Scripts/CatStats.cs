using UnityEngine;

public class CatStats : MonoBehaviour
{
    [Header("Stamina")]
    public float maxStamina = 100f;
    public float drainPerSecond = 25f;
    public float regenPerSecond = 15f;
    public float recoverThreshold = 25f;

    [Header("Hunger")]
    public float maxHunger = 100f;
    public float hungerDrainPerSecond = 1f;

    [Header("Current Stats")]
    public float stamina;
    public float hunger;
    public bool isExhausted;

    void Awake()
    {
        stamina = maxStamina;
        hunger = maxHunger;

        Debug.Log("CatStats loaded");
    }

    void Update()
    {
        // Hunger is reserved for the tail mechanic.
        hunger = Mathf.Max(
            0f,
            hunger - hungerDrainPerSecond * Time.deltaTime
        );
    }

    public void DrainStamina()
    {
        stamina = Mathf.Max(
            0f,
            stamina - drainPerSecond * Time.deltaTime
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

    public void RestoreHunger(float amount)
    {
        hunger = Mathf.Clamp(hunger + amount, 0f, maxHunger);
    }
}