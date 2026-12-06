
using UnityEngine;

public class SFXPlayer : MonoBehaviour
{
    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource mudSource;
    private AudioSource dogSource;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip catMeow;
    [SerializeField] private AudioClip puddleWalking;
    [SerializeField] private AudioClip dogBark;
    [SerializeField] private AudioClip catHiss;
    [SerializeField] private AudioClip buttonClick;

    private void Awake()
    {
        if (sfxSource != null)
        {
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }

        if (uiSource != null)
        {
            uiSource.playOnAwake = false;
            uiSource.loop = false;
            uiSource.spatialBlend = 0f;
        }

        if (mudSource != null)
        {
            mudSource.playOnAwake = false;
            mudSource.loop = true;
            mudSource.spatialBlend = 0f;
        }

        // Keep dog audio separate so it can stop when the dog returns
        // without cutting off other sound effects.
        if (dogSource == null)
            dogSource = gameObject.AddComponent<AudioSource>();

        dogSource.playOnAwake = false;
        dogSource.loop = false;
        dogSource.spatialBlend = 0f;
    }

    private float GetSFXVolume()
    {
        return AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip, GetSFXVolume());
    }

    public void PlayCatMeow() => PlaySFX(catMeow);
    public void PlayPuddleWalking() => PlaySFX(puddleWalking);
    public void PlayDogBark()
    {
        if (dogSource != null && dogBark != null)
            dogSource.PlayOneShot(dogBark, GetSFXVolume());
    }

    public void StopDogBark()
    {
        if (dogSource != null)
            dogSource.Stop();
    }
    public void PlayCatHiss() => PlaySFX(catHiss);

    public void PlayButtonClick()
    {
        if (uiSource != null && buttonClick != null)
            uiSource.PlayOneShot(buttonClick, GetSFXVolume());
    }

    public void StartMudLoop()
    {
        if (mudSource == null || puddleWalking == null)
            return;

        mudSource.clip = puddleWalking;
        mudSource.volume = GetSFXVolume();

        if (!mudSource.isPlaying)
            mudSource.Play();
    }

    public void StopMudLoop()
    {
        if (mudSource != null && mudSource.isPlaying)
            mudSource.Stop();
    }
}
