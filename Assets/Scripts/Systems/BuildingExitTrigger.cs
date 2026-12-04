using UnityEngine;

/// <summary>
/// Exit interior → return to the exterior island beside the entrance.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BuildingExitTrigger : MonoBehaviour
{
    [SerializeField] private string requiredTag = "Player";
    [SerializeField] private bool useKeyPress;
    [SerializeField] private KeyCode exitKey = KeyCode.E;

    private bool _playerInside;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(requiredTag)) return;
        if (!useKeyPress) TravelContext.ExitBuilding();
        else _playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(requiredTag)) _playerInside = false;
    }

    private void Update()
    {
        if (useKeyPress && _playerInside && Input.GetKeyDown(exitKey))
            TravelContext.ExitBuilding();
    }
}
