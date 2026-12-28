using UnityEngine;

/// <summary>Smoothly follows a target on X/Y, keeping the camera's own Z.</summary>
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    [SerializeField, Min(0f)] private float smoothTime = 0.15f;

    private Vector3 velocity;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 goal = new Vector3(target.position.x, target.position.y, transform.position.z);
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, smoothTime);
    }
}
