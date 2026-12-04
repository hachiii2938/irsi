using UnityEngine;

/// <summary>
/// Runtime-only helper spawned by the editor menu IRSI > Debug Walk To Portal Test.
/// Drives CharacterController toward a portal for a few seconds and logs progress.
/// </summary>
public class IRSI_WalkTestDriver : MonoBehaviour
{
    private CharacterController _cc;
    private PlayerMovement _pm;
    private Animator _anim;
    private Vector3 _target;
    private Vector3 _startPos;
    private string _picked;
    private float _elapsed;
    private float _logTimer;
    private const float Duration = 5f;

    public void Init(Vector3 target, string picked)
    {
        _cc = GetComponent<CharacterController>();
        _pm = GetComponent<PlayerMovement>();
        _anim = GetComponentInChildren<Animator>();
        _target = target;
        _picked = picked;
        if (_pm != null) _pm.enabled = false;

        _cc.enabled = false;
        transform.position = new Vector3(0f, -0.9f, 0f);
        _cc.enabled = true;
        _startPos = transform.position;
        Debug.Log($"[IRSI] WalkTest start pos={_startPos} target={_picked}@{_target} stepOffset={_cc.stepOffset} slope={_cc.slopeLimit}");
    }

    private void Update()
    {
        if (_cc == null) { Destroy(this); return; }
        _elapsed += Time.deltaTime;
        _logTimer += Time.deltaTime;

        var dir = _target - transform.position;
        dir.y = 0f;
        if (dir.magnitude > 0.05f) dir.Normalize();
        else dir = Vector3.zero;
        float gy = _cc.isGrounded ? -2f : -9.8f;
        _cc.Move((dir * 7f + Vector3.up * gy) * Time.deltaTime);

        if (_logTimer >= 0.33f)
        {
            _logTimer = 0f;
            var p = transform.position;
            var st = _anim != null ? _anim.GetCurrentAnimatorStateInfo(0) : default;
            string state = _anim == null ? "?" : st.IsName("Walk") ? "Walk" : st.IsName("Idle") ? "Idle" : "Other";
            Debug.Log($"[IRSI] WalkTest t={_elapsed:F1} pos=({p.x:F1},{p.y:F2},{p.z:F1}) state={state} normTime={st.normalizedTime:F2}");
        }

        if (_elapsed >= Duration)
        {
            float dist = XZDist(transform.position, _target);
            float moved = XZDist(transform.position, _startPos);
            Debug.Log($"[IRSI] WalkTest END pos={transform.position} XZ dist to portal={dist:F2} moved={moved:F1} -> {(dist < 4f ? "REACHED portal area" : moved > 20f ? "CLEARED path (still approaching)" : "STOPPED SHORT")}");
            if (_pm != null) _pm.enabled = true;
            Destroy(this);
        }
    }

    private static float XZDist(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
