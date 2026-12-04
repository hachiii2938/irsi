using UnityEngine;

/// <summary>
/// Hub ↔ island exterior travel (ferry / road portals).
/// </summary>
[RequireComponent(typeof(Collider))]
public class IslandTravelTrigger : MonoBehaviour
{
    [SerializeField] private string targetScene = SceneNames.Island1SchoolExterior;
    [SerializeField] private string spawnId = "HubArrival";
    [SerializeField] private string requiredTag = "Player";

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(requiredTag)) return;
        TravelContext.TravelTo(targetScene, spawnId);
    }
}
