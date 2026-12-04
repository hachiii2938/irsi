using UnityEngine;

/// <summary>
/// 可互動物件基底：公告欄、活動入口等
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] protected float interactDistance = 3f;
    [SerializeField] protected KeyCode interactKey = KeyCode.E;

    protected GameObject _player;

    protected virtual void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player");
        if (_player == null)
            _player = GameObject.Find("Player");
    }

    protected virtual void Update()
    {
        if (_player == null) return;
        if (Vector3.Distance(transform.position, _player.transform.position) <= interactDistance)
        {
            if (Input.GetKeyDown(interactKey))
            {
                OnInteract();
            }
        }
    }

    protected abstract void OnInteract();
}
