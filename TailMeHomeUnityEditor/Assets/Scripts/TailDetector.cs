
using System.Collections.Generic;
using UnityEngine;

public class TailDetector : MonoBehaviour
{
    [Header("Detected Objects")]
    public TailInteractable nearbyObject;

    // Keeps track of every interactable object inside the detection area.
    private List<TailInteractable> nearbyObjects = new List<TailInteractable>();

    // Detect objects entering the tail's detection area.
    private void OnTriggerEnter(Collider other)
    {
        TailInteractable interactable =
            other.GetComponentInParent<TailInteractable>();

        if (interactable != null && !nearbyObjects.Contains(interactable))
        {
            nearbyObjects.Add(interactable);

            Debug.Log("Tail detected: " + interactable.gameObject.name);
        }

        UpdateNearbyObject();
    }

    // Remove objects that leave the detection area.
    private void OnTriggerExit(Collider other)
    {
        TailInteractable interactable =
            other.GetComponentInParent<TailInteractable>();

        if (interactable != null)
        {
            nearbyObjects.Remove(interactable);

            Debug.Log("Tail lost sight of: " + interactable.gameObject.name);
        }

        UpdateNearbyObject();
    }

    // Find the closest object of a particular category.
    public TailInteractable GetNearbyTarget(TailTargetType targetType)
    {
        TailInteractable closestTarget = null;
        float closestDistance = Mathf.Infinity;

        foreach (TailInteractable target in nearbyObjects)
        {
            if (target == null || target.targetType != targetType)
                continue;

            float distance = (target.GetGrabPosition() - transform.position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestTarget = target;
            }
        }

        return closestTarget;
    }

    // Keep the original nearbyObject reference updated.
    private void UpdateNearbyObject()
    {
        nearbyObject = null;

        float closestDistance = Mathf.Infinity;

        foreach (TailInteractable target in nearbyObjects)
        {
            if (target == null)
                continue;

            float distance = (target.GetGrabPosition() - transform.position).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                nearbyObject = target;
            }
        }
    }
}
