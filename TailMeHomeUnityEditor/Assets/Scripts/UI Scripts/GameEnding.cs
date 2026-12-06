
using UnityEngine;
using System.Collections;

public class GameEnding : MonoBehaviour
{
    [Header("Ending References")]
    public GameObject endingPanel;
    public CameraTracker cameraTracker;
    public Transform houseCameraTarget;
    public IrisTransitionController irisTransition;

    private bool hasEnded = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasEnded) return;

        CatController cat = other.GetComponentInParent<CatController>();

        if (cat != null)
        {
            hasEnded = true;

            // Stop the cat from moving
            cat.enabled = false;

            // Begin the ending sequence
            StartCoroutine(PlayEndingSequence());
        }
    }

    private IEnumerator PlayEndingSequence()
    {
        // Keep the ending panel hidden initially
        if (endingPanel != null)
            endingPanel.SetActive(false);

        // Move the camera to the house
        if (cameraTracker != null && houseCameraTarget != null)
        {
            cameraTracker.BeginEndingView(houseCameraTarget);

            yield return new WaitUntil(
                () => cameraTracker.IsEndingCameraSettled
            );
        }

        // Play the iris transition
        if (irisTransition != null)
        {
            yield return StartCoroutine(
                irisTransition.PlayEndingTransition()
            );
        }
        else if (endingPanel != null)
        {
            endingPanel.SetActive(true);
        }

        Debug.Log("Game Complete! The cat made it home.");
    }
}
