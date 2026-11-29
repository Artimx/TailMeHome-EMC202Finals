using UnityEngine;

public class CameraTracker : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 12f, -7f);
    public float smoothTime = 0.15f;

    Vector3 velocity;

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime);
        transform.rotation = Quaternion.LookRotation(target.position - transform.position, Vector3.up);
    }
}
