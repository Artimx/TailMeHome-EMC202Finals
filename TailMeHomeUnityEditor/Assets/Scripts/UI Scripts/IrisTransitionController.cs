
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

public class IrisTransitionController : MonoBehaviour
{
    [Header("References")]
    public Image irisImage;
    public GameEnding gameEnding;

    [Header("Animation Settings")]
    public float closeDuration = 1f;
    public float openDuration = 1.2f;
    public float blackoutDuration = 0.3f;

    private Material irisMaterial;
    private static readonly int RadiusID = Shader.PropertyToID("_Radius");

    private void Awake()
    {
        if (irisImage != null)
        {
            irisMaterial = Instantiate(irisImage.material);
            irisImage.material = irisMaterial;
            irisMaterial.SetFloat(RadiusID, 1.5f);
        }
    }

    public IEnumerator PlayEndingTransition()
    {
        if (irisImage == null || irisMaterial == null)
            yield break;

        // Activate the black overlay
        irisImage.gameObject.SetActive(true);

        // Start with the screen fully revealed
        irisMaterial.SetFloat(RadiusID, 1.5f);

        // Close the iris
        yield return irisMaterial.DOFloat(
            0f,
            RadiusID,
            closeDuration
        ).SetEase(Ease.InOutSine).WaitForCompletion();

        // Brief blackout
        yield return new WaitForSeconds(blackoutDuration);

        // Show the ending panel underneath the overlay
        if (gameEnding != null && gameEnding.endingPanel != null)
        {
            gameEnding.endingPanel.SetActive(true);
        }

        // Open the iris
        yield return irisMaterial.DOFloat(
            1.5f,
            RadiusID,
            openDuration
        ).SetEase(Ease.InOutSine).WaitForCompletion();

        // Hide the overlay
        irisImage.gameObject.SetActive(false);
    }
}
