using UnityEngine;

/// <summary>Play-mode probe: step across the room, then into a wall, and log whether we stay up.</summary>
public class IRSI_InteriorWalkProbe : MonoBehaviour
{
    private CharacterController _cc;
    private PlayerMovement _pm;
    private Vector3 _start;
    private float _t;
    private int _phase;

    public void Begin()
    {
        _cc = GetComponent<CharacterController>();
        _pm = GetComponent<PlayerMovement>();
        if (_pm != null) _pm.enabled = false;
        _start = transform.position;
        _t = 0f;
        _phase = 0;
        Debug.Log("[IRSI] InteriorWalk start " + _start + " scale=" + transform.localScale.y);
    }

    private void Update()
    {
        if (_cc == null) { Destroy(this); return; }
        _t += Time.deltaTime;
        Vector3 dir = _phase == 0 ? Vector3.right : Vector3.back;
        float gy = _cc.isGrounded ? -2f : -9.8f;
        _cc.Move((dir * 1.2f + Vector3.up * gy) * Time.deltaTime);
        float limit = _phase == 0 ? 1.2f : 2.4f;
        if (_t < limit) return;

        if (_phase == 0)
        {
            float moved = Mathf.Abs(transform.position.x - _start.x);
            bool up = transform.position.y > _start.y - 0.4f;
            Debug.Log($"[IRSI] InteriorWalk OPEN pos={transform.position} movedX={moved:F2} up={up} -> {(moved > 0.6f && up ? "PASS" : "FAIL")}");
            _phase = 1;
            _t = 0f;
            _start = transform.position;
            return;
        }

        float intoWall = Mathf.Abs(transform.position.z - _start.z);
        bool stillUp = transform.position.y > -0.3f;
        // Floor ends near 1.7m; a wall should stop us before we drop off.
        bool blocked = intoWall < 1.85f && stillUp;
        Debug.Log($"[IRSI] InteriorWalk WALL pos={transform.position} movedZ={intoWall:F2} up={stillUp} -> {(blocked ? "PASS" : "FAIL")}");
        if (_pm != null) _pm.enabled = true;
        Destroy(this);
    }
}
