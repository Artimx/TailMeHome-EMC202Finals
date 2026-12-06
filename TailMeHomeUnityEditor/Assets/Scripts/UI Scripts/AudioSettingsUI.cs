
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class AudioSettingsUI : MonoBehaviour
{
    [Header("Audio Sliders")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    private AudioManager audioManager;
    private Coroutine connectionRoutine;

    private void OnEnable()
    {
        connectionRoutine = StartCoroutine(ConnectWhenReady());
    }

    private void OnDisable()
    {
        if (connectionRoutine != null)
        {
            StopCoroutine(connectionRoutine);
            connectionRoutine = null;
        }

        if (bgmSlider != null)
            bgmSlider.onValueChanged.RemoveListener(SetBGMVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
    }

    private IEnumerator ConnectWhenReady()
    {
        float elapsed = 0f;

        while (AudioManager.Instance == null && elapsed < 5f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        audioManager = AudioManager.Instance;

        if (audioManager == null)
        {
            Debug.LogError("AudioManager was not found after waiting!");
            yield break;
        }

        if (bgmSlider != null)
        {
            bgmSlider.minValue = 0f;
            bgmSlider.maxValue = 1f;

            bgmSlider.SetValueWithoutNotify(audioManager.bgmVolume);

            bgmSlider.onValueChanged.RemoveListener(SetBGMVolume);
            bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;

            sfxSlider.SetValueWithoutNotify(audioManager.sfxVolume);

            sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        }

        Debug.Log("Audio Settings Connected Successfully!");
    }

    private void SetBGMVolume(float volume)
    {
        if (audioManager != null)
            audioManager.SetBGMVolume(volume);
    }

    private void SetSFXVolume(float volume)
    {
        if (audioManager != null)
            audioManager.SetSFXVolume(volume);
    }
}
