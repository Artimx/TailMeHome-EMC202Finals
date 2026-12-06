
using UnityEngine;
using UnityEngine.UI;

public class StatsBarUI : MonoBehaviour
{
    [Header("Player References")]
    public CatStats catStats;

    [Header("Stat Sliders")]
    public Slider healthSlider;
    public Slider hungerSlider;
    public Slider staminaSlider;

    void Start()
    {
        if (catStats == null)
        {
            Debug.LogError("StatsBarUI: CatStats is missing!");
            return;
        }

        // Set up Health Slider.
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = catStats.maxHealth;
            healthSlider.value = catStats.health;
        }

        // Set up Hunger Slider.
        if (hungerSlider != null)
        {
            hungerSlider.minValue = 0f;
            hungerSlider.maxValue = catStats.maxHunger;
            hungerSlider.value = catStats.hunger;
        }

        // Set up Stamina Slider.
        if (staminaSlider != null)
        {
            staminaSlider.minValue = 0f;
            staminaSlider.maxValue = catStats.maxStamina;
            staminaSlider.value = catStats.stamina;
        }
    }

    void Update()
    {
        if (catStats == null) return;

        // Update Health.
        if (healthSlider != null)
            healthSlider.value = catStats.health;

        // Update Hunger.
        if (hungerSlider != null)
            hungerSlider.value = catStats.hunger;

        // Update Stamina.
        if (staminaSlider != null)
            staminaSlider.value = catStats.stamina;
    }
}
