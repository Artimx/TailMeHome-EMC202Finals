
using UnityEngine;

// Types of objects the tail can interact with.
public enum TailTargetType
{
    Mud,
    Lamppost,
    Dog,
    Other
}

public class TailInteractable : MonoBehaviour
{
    [Header("Tail Behavior")]
    public TailTargetType targetType;

    [Header("Tail Grab Settings")]
    [Tooltip("The exact position where the tail should grab this object.")]
    public Transform grabPoint;

    void Awake()
    {
        if (grabPoint == null && targetType != TailTargetType.Dog)
        {
            Debug.LogWarning(
                "TailInteractable: No Grab Point assigned on " + gameObject.name
            );
        }
    }

    // Returns the position where the tail should reach.
    public Vector3 GetGrabPosition()
    {
        if (grabPoint != null)
        {
            return grabPoint.position;
        }

        return transform.position;
    }
}
