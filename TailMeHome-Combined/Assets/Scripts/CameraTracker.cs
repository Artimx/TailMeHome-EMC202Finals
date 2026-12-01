
using UnityEngine;

public class CameraTracker : MonoBehaviour
{
    [Header("Normal Camera")]
    public Transform target;
    public Vector3 offset = new Vector3(0f, 12f, -7f);
    public float smoothTime = 0.15f;

    [Header("Ending Camera")]
    public Vector3 endingOffset = new Vector3(0f, 22f, -14f);
    public Vector3 endingLookAtOffset = new Vector3(0f, 1f, 0f);
    public float endingSmoothTime = 1.2f;
    public float endingRotationSpeed = 2f;

    private Vector3 velocity;
    private Transform endingTarget;
    private bool isEnding = false;

    public bool IsEndingCameraSettled { get; private set; }

    void LateUpdate()
    {
        if (isEnding)
        {
            UpdateEndingCamera();
            return;
        }

        if (target == null) return;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            target.position + offset,
            ref velocity,
            smoothTime
        );

        transform.rotation = Quaternion.LookRotation(
            target.position - transform.position,
            Vector3.up
        );
    }

    public void BeginEndingView(Transform house)
    {
        if (house == null) return;

        endingTarget = house;
        isEnding = true;
        velocity = Vector3.zero;
        IsEndingCameraSettled = false;
    }

    private void UpdateEndingCamera()
    {
        if (endingTarget == null) return;

        Vector3 desiredPosition = endingTarget.position + endingOffset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            endingSmoothTime
        );

        Vector3 lookPosition = endingTarget.position + endingLookAtOffset;

        Quaternion desiredRotation = Quaternion.LookRotation(
            lookPosition - transform.position,
            Vector3.up
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            endingRotationSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, desiredPosition) < 0.1f &&
            Quaternion.Angle(transform.rotation, desiredRotation) < 1f)
        {
            IsEndingCameraSettled = true;
        }
    }
}
