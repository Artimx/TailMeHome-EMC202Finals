using UnityEngine;

public class BillboardToCamera : MonoBehaviour
{
    private Camera targetCamera;
    private Transform followTarget;
    private Vector3 followOffset;
    private Vector3 worldScale;

    private void Awake()
    {
        targetCamera = Camera.main;

        // Keep following the tail's position, but detach so the tail's
        // animated/non-uniform scale cannot distort the sprite.
        followTarget = transform.parent;
        followOffset = transform.localPosition;
        worldScale = transform.lossyScale;

        if (followTarget != null)
            transform.SetParent(null, true);

        transform.localScale = worldScale;
    }

    private void LateUpdate()
    {
        if (followTarget != null)
            transform.position = followTarget.TransformPoint(followOffset);

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera != null)
            transform.rotation = targetCamera.transform.rotation;

    }
}
