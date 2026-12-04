using UnityEngine;

/// <summary>
/// Fixed perspective shot for a small interior. Holds the framed corner view
/// (the HK room still) instead of the exterior diorama follow camera.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public class InteriorRoomCamera : MonoBehaviour
{
    [SerializeField] private Vector3 holdPosition;
    [SerializeField] private Vector3 lookPoint;
    [SerializeField] private float fieldOfView = 40f;
    [SerializeField] private Color background = new Color(0.93f, 0.88f, 0.82f);

    private void Awake()
    {
        Apply();
    }

    private void LateUpdate()
    {
        var follow = GetComponent<MainIslandCameraFollow>();
        if (follow != null) follow.enabled = false;
        Snap();
    }

    private void Apply()
    {
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.orthographic = false;
            cam.fieldOfView = fieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
        }
        var follow = GetComponent<MainIslandCameraFollow>();
        if (follow != null) Destroy(follow);
        Snap();
    }

    private void Snap()
    {
        if (holdPosition.sqrMagnitude > 0.01f)
            transform.position = holdPosition;
        if (lookPoint.sqrMagnitude > 0.01f)
            transform.LookAt(lookPoint);
    }
}
