using System.Collections;
using UnityEngine;

public class CatAmbientMeow : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private SFXPlayer sfxPlayer;

    [Header("Random Meow Timing")]
    [SerializeField] private float minimumInterval = 20f;
    [SerializeField] private float maximumInterval = 40f;

    private void Start()
    {
        if (sfxPlayer == null)
            sfxPlayer = FindFirstObjectByType<SFXPlayer>();

        StartCoroutine(PlayRandomMeows());
    }

    private IEnumerator PlayRandomMeows()
    {
        while (true)
        {
            float shortest = Mathf.Max(1f, Mathf.Min(minimumInterval, maximumInterval));
            float longest = Mathf.Max(shortest, Mathf.Max(minimumInterval, maximumInterval));
            yield return new WaitForSeconds(Random.Range(shortest, longest));

            if (sfxPlayer != null)
                sfxPlayer.PlayCatMeow();
        }
    }
}
