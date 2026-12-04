using UnityEngine;

/// <summary>
/// Feeds the Animator "Speed" parameter from CharacterController velocity so the
/// Humanoid Idle/Walk locomotion controller switches states. Falls back to input axes
/// when velocity is unavailable (e.g. controller disabled).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerAnimDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float dampTime = 0.15f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private CharacterController _cc;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = true;
            smr.skinnedMotionVectors = false;
            smr.quality = SkinQuality.Bone4;
        }
    }

    private void Update()
    {
        if (animator == null || !animator.enabled) return;

        float speed = 0f;
        if (_cc != null && _cc.enabled)
        {
            var v = _cc.velocity;
            v.y = 0f;
            speed = v.magnitude;
        }
        else
        {
            float h = Input.GetAxisRaw("Horizontal");
            float vIn = Input.GetAxisRaw("Vertical");
            speed = new Vector2(h, vIn).magnitude;
        }

        animator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);
    }
}
