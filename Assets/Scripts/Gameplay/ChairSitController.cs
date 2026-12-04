using UnityEngine;

/// <summary>
/// Sit at Imp_Chair: switch to desk camera; while seated E toggles desk fold; Esc / re-interact stands.
/// </summary>
public class ChairSitController : Interactable
{
    [SerializeField] private DeskFoldController deskFold;
    [SerializeField] private Transform sitCameraPose;
    [SerializeField] private KeyCode standKey = KeyCode.Escape;
    [SerializeField] private bool allowMouseClick = true;

    private bool _seated;
    private PlayerMovement _movement;
    private MainIslandCameraFollow _follow;
    private Camera _mainCam;
    private Vector3 _camPosBefore;
    private Quaternion _camRotBefore;
    private bool _followWasEnabled;

    public bool IsSeated => _seated;

    protected override void Start()
    {
        base.Start();
        if (deskFold == null)
            deskFold = FindObjectOfType<DeskFoldController>();
        if (sitCameraPose == null)
            sitCameraPose = ResolveSitPose();

        EnsureChairCollider();
    }

    private Transform ResolveSitPose()
    {
        var hk = GameObject.Find("HK_Cam");
        if (hk != null) return hk.transform;
        // FBX sometimes suffixes names
        foreach (var cam in FindObjectsOfType<Camera>())
        {
            if (cam.name.StartsWith("HK_Cam")) return cam.transform;
        }
        var t = transform.root.GetComponentsInChildren<Transform>(true);
        foreach (var x in t)
        {
            if (x.name.StartsWith("HK_Cam")) return x;
        }
        return null;
    }

    private void EnsureChairCollider()
    {
        if (GetComponentInChildren<Collider>() != null) return;
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.45f, 0f);
        box.size = new Vector3(0.55f, 0.9f, 0.55f);
        box.isTrigger = true;
    }

    protected override void Update()
    {
        if (_player == null)
        {
            _player = GameObject.FindGameObjectWithTag("Player");
            if (_player == null) _player = GameObject.Find("Player");
        }

        if (_seated)
        {
            if (Input.GetKeyDown(standKey))
                StandUp();
            else if (Input.GetKeyDown(interactKey) && deskFold != null)
                deskFold.ToggleFold();
            return;
        }

        if (_player == null) return;
        float dist = Vector3.Distance(transform.position, _player.transform.position);
        if (dist <= interactDistance && Input.GetKeyDown(interactKey))
            OnInteract();

        if (allowMouseClick && Input.GetMouseButtonDown(0))
            TryClickSit();
    }

    private void TryClickSit()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var ray = cam.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 12f)) return;
        if (hit.transform == transform || hit.transform.IsChildOf(transform))
            OnInteract();
    }

    protected override void OnInteract()
    {
        if (_seated) StandUp();
        else SitDown();
    }

    public void SitDown()
    {
        if (_seated) return;
        _seated = true;

        if (_player != null)
        {
            _movement = _player.GetComponent<PlayerMovement>();
            if (_movement != null) _movement.enabled = false;
        }

        _mainCam = Camera.main;
        if (_mainCam != null)
        {
            _follow = _mainCam.GetComponent<MainIslandCameraFollow>();
            if (_follow != null)
            {
                _followWasEnabled = _follow.enabled;
                _follow.enabled = false;
            }

            _camPosBefore = _mainCam.transform.position;
            _camRotBefore = _mainCam.transform.rotation;

            if (sitCameraPose != null)
            {
                _mainCam.transform.position = sitCameraPose.position;
                _mainCam.transform.rotation = sitCameraPose.rotation;
            }
        }

        if (deskFold != null)
            deskFold.SuppressDirectInteract = true;
    }

    public void StandUp()
    {
        if (!_seated) return;
        _seated = false;

        if (_movement != null) _movement.enabled = true;

        if (_mainCam != null)
        {
            if (_follow != null)
                _follow.enabled = _followWasEnabled;
            // Follow will re-snap next LateUpdate; keep last sit pose until then is fine
        }

        if (deskFold != null)
            deskFold.SuppressDirectInteract = false;
    }
}
