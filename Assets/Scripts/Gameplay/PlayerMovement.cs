using UnityEngine;

/// <summary>
/// Player locomotion on XZ with gravity. Movement is camera-relative so WASD
/// matches on-screen up/left/down/right. SpeedMultiplier is driven by AuraManager.
/// Falls back to the last grounded spot if the player somehow drops through the world.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float sprintSpeed = 12f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float rotateSpeed = 10f;
    [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
    [SerializeField] private float fallRecoverDepth = 8f;

    /// <summary>1 = full speed; lowered when Aura is low.</summary>
    public float SpeedMultiplier { get; set; } = 1f;

    private CharacterController _controller;
    private Vector3 _velocity;
    private Vector3 _lastGrounded;
    private bool _hasGrounded;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        if (CompareTag("Untagged"))
            gameObject.tag = "Player";
        _lastGrounded = transform.position;
    }

    private void Start()
    {
        EnsureCameraFollow();
        ApplyPendingSpawn();
        _lastGrounded = transform.position;
        _hasGrounded = true;
    }

    private void EnsureCameraFollow()
    {
        var cam = Camera.main;
        if (cam == null) return;
        // Interior rooms own the shot. Don't stack the exterior diorama follow on top.
        if (cam.GetComponent<InteriorRoomCamera>() != null)
        {
            var existing = cam.GetComponent<MainIslandCameraFollow>();
            if (existing != null) existing.enabled = false;
            return;
        }
        if (cam.GetComponent<MainIslandCameraFollow>() == null)
            cam.gameObject.AddComponent<MainIslandCameraFollow>();
    }

    private void ApplyPendingSpawn()
    {
        if (string.IsNullOrEmpty(TravelContext.PendingSpawnId)) return;
        var spawn = GameObject.Find("Spawn_" + TravelContext.PendingSpawnId);
        if (spawn == null) spawn = GameObject.Find(TravelContext.PendingSpawnId);
        if (spawn != null)
        {
            _controller.enabled = false;
            transform.position = spawn.transform.position;
            transform.rotation = spawn.transform.rotation;
            _controller.enabled = true;
            _lastGrounded = transform.position;
            _hasGrounded = true;
        }
        TravelContext.PendingSpawnId = "";
    }

    private void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 move = CameraRelativeMove(h, v);
        if (move.magnitude >= 0.1f)
        {
            float speed = Input.GetKey(sprintKey) ? sprintSpeed : moveSpeed;
            move = move * speed * SpeedMultiplier;
            var look = Quaternion.LookRotation(move.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, rotateSpeed * Time.deltaTime);
        }
        else
        {
            move = Vector3.zero;
        }

        // Single Move call — separate horizontal+gravity Moves cause grounded flicker.
        bool grounded = _controller.isGrounded;
        if (grounded && _velocity.y < 0f)
            _velocity.y = -2f;
        _velocity.y += gravity * Time.deltaTime;
        _controller.Move((move + _velocity) * Time.deltaTime);

        if (_controller.isGrounded)
        {
            _lastGrounded = transform.position;
            _hasGrounded = true;
        }
        else if (_hasGrounded && transform.position.y < _lastGrounded.y - fallRecoverDepth)
        {
            RecoverFromFall();
        }
    }

    /// <summary>
    /// Maps WASD onto the camera's on-screen axes (XZ only). Falls back to world
    /// axes if there is no camera.
    /// </summary>
    private static Vector3 CameraRelativeMove(float h, float v)
    {
        var cam = Camera.main;
        if (cam == null)
            return new Vector3(h, 0f, v).normalized;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        Vector3 right = cam.transform.right;
        right.y = 0f;

        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        else forward.Normalize();
        if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
        else right.Normalize();

        return (forward * v + right * h).normalized;
    }

    private void RecoverFromFall()
    {
        _controller.enabled = false;
        transform.position = _lastGrounded + Vector3.up * 0.2f;
        _controller.enabled = true;
        _velocity = Vector3.zero;
        Debug.Log("[IRSI] Player recovered from fall -> " + transform.position);
    }
}
