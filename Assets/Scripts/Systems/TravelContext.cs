/// <summary>
/// Remembers which exterior island / entrance to return to after an interior scene.
/// </summary>
public static class TravelContext
{
    public static string LastExteriorScene = SceneNames.MainIsland;
    public static string LastEntranceId = "";
    public static string PendingSpawnId = "";

    public static void EnterBuilding(string exteriorScene, string entranceId, string interiorScene)
    {
        LastExteriorScene = exteriorScene;
        LastEntranceId = entranceId;
        PendingSpawnId = entranceId;
        UITransition.GoToScene(interiorScene);
    }

    public static void ExitBuilding()
    {
        PendingSpawnId = LastEntranceId;
        var scene = string.IsNullOrEmpty(LastExteriorScene) ? SceneNames.MainIsland : LastExteriorScene;
        UITransition.GoToScene(scene);
    }

    public static void TravelTo(string sceneName, string spawnId = "")
    {
        PendingSpawnId = spawnId;
        UITransition.GoToScene(sceneName);
    }
}
