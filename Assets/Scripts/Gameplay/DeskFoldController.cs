using System.Collections;
using UnityEngine;

/// <summary>
/// Hinge open/close for Blender secretary desk (Imp_DeskHinge).
/// E to toggle when near; also driven by <see cref="FoldableSanctuary"/> / chair sit mode.
/// </summary>
public class DeskFoldController : Interactable
{
    [SerializeField] private Transform hinge;
    [SerializeField] private Vector3 openLocalEuler = Vector3.zero;
    [SerializeField] private Vector3 closedLocalEuler = new Vector3(90f, 0f, 0f);
    [SerializeField] private float foldSeconds = 0.28f;
    [SerializeField] private bool startOpen = true;
    [SerializeField] private float landShakeSeconds = 0.18f;
    [SerializeField] private float landShakeDegrees = 5f;
    [SerializeField] private int landShakeBounces = 3;

    private bool _isOpen = true;
    private bool _busy;
    private Coroutine _anim;

    public bool IsOpen => _isOpen;
    public bool IsBusy => _busy;

    /// <summary>When true, chair sit mode owns the E key — skip base Interactable.</summary>
    public bool SuppressDirectInteract { get; set; }

    protected override void Start()
    {
        base.Start();
        if (hinge == null)
        {
            var t = FindDeep(transform, "Imp_DeskHinge");
            if (t == null) t = transform.Find("DeskHingePivot");
            if (t == null) t = FindDeep(transform, "DeskHingePivot");
            if (t == null)
            {
                var go = GameObject.Find("Imp_DeskHinge");
                if (go != null) t = go.transform;
            }
            hinge = t;
        }

        _isOpen = startOpen;
        if (hinge != null)
            hinge.localRotation = Quaternion.Euler(_isOpen ? openLocalEuler : closedLocalEuler);
    }

    protected override void Update()
    {
        if (SuppressDirectInteract) return;
        base.Update();
    }

    protected override void OnInteract()
    {
        ToggleFold();
    }

    public void ToggleFold()
    {
        if (_busy) return;
        SetFolded(!_isOpen);
    }

    /// <summary>true = closed (disguise), false = open (real).</summary>
    public void SetFolded(bool closed)
    {
        bool wantOpen = !closed;
        if (_busy) return;
        if (wantOpen == _isOpen && _anim == null) return;
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(AnimateTo(wantOpen));
    }

    public void PlayClose() => SetFolded(true);
    public void PlayOpen() => SetFolded(false);

    private IEnumerator AnimateTo(bool open)
    {
        if (hinge == null)
        {
            _isOpen = open;
            yield break;
        }

        _busy = true;
        Quaternion from = hinge.localRotation;
        Quaternion to = Quaternion.Euler(open ? openLocalEuler : closedLocalEuler);
        float t = 0f;
        float dur = Mathf.Max(0.05f, foldSeconds);
        while (t < dur)
        {
            t += Time.deltaTime;
            hinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / dur));
            yield return null;
        }

        hinge.localRotation = to;
        _isOpen = open;

        if (open)
            yield return LandShake();

        _busy = false;
        _anim = null;
    }

    private IEnumerator LandShake()
    {
        if (hinge == null) yield break;
        Quaternion rest = Quaternion.Euler(openLocalEuler);
        // Overshoot around local X (flap axis), then decay
        float axisSign = closedLocalEuler.x >= 0f ? 1f : -1f;
        float shakeDur = Mathf.Max(0.05f, landShakeSeconds);
        float t = 0f;
        while (t < shakeDur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / shakeDur);
            float envelope = (1f - u) * (1f - u);
            float wobble = Mathf.Sin(u * landShakeBounces * Mathf.PI) * landShakeDegrees * envelope * axisSign;
            hinge.localRotation = rest * Quaternion.Euler(wobble, 0f, 0f);
            yield return null;
        }

        hinge.localRotation = rest;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var f = FindDeep(root.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }
}
