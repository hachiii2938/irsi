using UnityEngine;

/// <summary>
/// Walk into a building shell on an exterior island → load interior gameplay scene.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BuildingEntranceTrigger : MonoBehaviour
{
    [SerializeField] private string interiorScene = SceneNames.InteriorAffirmationHall;
    [SerializeField] private string entranceId = "DoorA";
    [SerializeField] private string exteriorSceneOverride = "";
    [SerializeField] private string requiredTag = "Player";

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(requiredTag)) return;
        var exterior = string.IsNullOrEmpty(exteriorSceneOverride)
            ? UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            : exteriorSceneOverride;
        TravelContext.EnterBuilding(exterior, entranceId, interiorScene);
    }
}
