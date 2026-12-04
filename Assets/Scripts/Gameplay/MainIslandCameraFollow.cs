using UnityEngine;

/// <summary>
/// Third-person follow camera. Look-at uses chest height for the skinned character.
/// Exterior island scenes can enable the orthographic diorama mode (high diagonal
/// angle, solid background); defaults keep the original interior follow behavior.
/// </summary>
[DisallowMultipleComponent]
public class MainIslandCameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 9f, -11f);
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 2.2f, 0f);
    [SerializeField] private float smoothTime = 0f;

    [Header("Diorama Mode (exterior islands)")]
    [SerializeField] private bool applyOrthographic = false;
    [SerializeField] private float orthoSize = 13f;
    [SerializeField] private Color backgroundColor = new Color(0.85f, 0.82f, 0.76f);

    private Transform _target;
    private Vector3 _velocity;

    private void Awake()
    {
        if (applyOrthographic)
        {
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = orthoSize;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = backgroundColor;
                cam.farClipPlane = 500f;
            }
        }
        FindTarget();
        // Snap once so the first frame isn't stuck at the scene's leftover camera pose
        // (SmoothDamp would otherwise ease in from an unrelated edit-time transform).
        if (_target != null)
        {
            transform.position = _target.position + offset;
            transform.LookAt(_target.position + lookAtOffset);
            _velocity = Vector3.zero;
        }
    }

    private void LateUpdate()
    {
        if (_target == null) FindTarget();
        if (_target == null) return;

        var goal = _target.position + offset;
        transform.position = smoothTime > 0f
            ? Vector3.SmoothDamp(transform.position, goal, ref _velocity, smoothTime)
            : goal;
        transform.LookAt(_target.position + lookAtOffset);
    }

    private void FindTarget()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) p = GameObject.Find("Player");
        if (p != null) _target = p.transform;
    }
}
