using UnityEngine;

/// <summary>
/// Runtime helper for IRSI > Verify Move And Bounds.
/// Phase 0: drive toward an edge and confirm a wall stops the player.
/// Phase 1: stand on the floor so PlayerMovement records lastGrounded.
/// Phase 2: drop below the island and confirm recovery.
/// </summary>
public class IRSI_BoundsTestDriver : MonoBehaviour
{
    private CharacterController _cc;
    private PlayerMovement _pm;
    private Vector3 _start;
    private Vector3 _dir;
    private float _speed;
    private float _duration;
    private float _elapsed;
    private int _phase;

    public void Init(Vector3 start, Vector3 dir, float speed, float duration, PlayerMovement pm)
    {
        _cc = GetComponent<CharacterController>();
        _pm = pm;
        _start = start;
        _dir = dir.normalized;
        _speed = speed;
        _duration = duration;
        _elapsed = 0f;
        _phase = 0;
        Debug.Log($"[IRSI] BoundsTest EDGE start={start} dir={_dir}");
    }

    private void Update()
    {
        if (_cc == null) { Destroy(this); return; }
        _elapsed += Time.deltaTime;

        if (_phase == 0)
        {
            float gy = _cc.isGrounded ? -2f : -9.8f;
            _cc.Move((_dir * _speed + Vector3.up * gy) * Time.deltaTime);
            if (_elapsed < _duration) return;

            float moved = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_start.x, 0f, _start.z));
            // Without a wall, 12 u/s for 2s ≈ 24u. A wall near the lip should stop within ~6u.
            bool blocked = moved < _speed * _duration * 0.5f;
            bool stillUp = transform.position.y > _start.y - 3f;
            Debug.Log($"[IRSI] BoundsTest EDGE END pos={transform.position} movedXZ={moved:F1} " +
                      $"blocked={blocked} stillUp={stillUp} -> {(blocked && stillUp ? "PASS" : "FAIL")}");

            _cc.enabled = false;
            transform.position = _start;
            _cc.enabled = true;
            if (_pm != null) _pm.enabled = true;
            _phase = 1;
            _elapsed = 0f;
            Debug.Log($"[IRSI] BoundsTest FALL arming at {_start}");
        }
        else if (_phase == 1)
        {
            if (_elapsed < 0.15f) return;
            _cc.enabled = false;
            transform.position = _start + Vector3.down * 20f;
            _cc.enabled = true;
            _phase = 2;
            _elapsed = 0f;
            Debug.Log($"[IRSI] BoundsTest FALL dropped to {transform.position}");
        }
        else if (_phase == 2)
        {
            if (_elapsed < 0.5f) return;
            bool recovered = transform.position.y > _start.y - 5f;
            Debug.Log($"[IRSI] BoundsTest FALL END pos={transform.position} recovered={recovered} -> {(recovered ? "PASS" : "FAIL")}");
            if (_pm != null) _pm.enabled = true;
            Destroy(this);
        }
    }
}
