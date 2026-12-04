using UnityEditor;
using UnityEngine;

/// <summary>
/// Play-mode walk test: spawns a runtime IRSI_WalkTestDriver on the Player.
/// Menu: IRSI > Debug Walk To Portal Test
/// </summary>
public static class IRSI_DebugWalkTest
{
    private static int _runCount;

    [MenuItem("IRSI/Debug Walk To Portal Test")]
    public static void StartWalkTest()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Enter Play mode first.");
            return;
        }
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null) { Debug.LogWarning("[IRSI] No Player."); return; }

        var portalNames = new[] { "Portal_School", "Portal_Home", "Portal_City", "FerryToMainIsland" };
        GameObject portal = null;
        string picked = "";
        for (int i = 0; i < portalNames.Length; i++)
        {
            var name = portalNames[(_runCount + i) % portalNames.Length];
            portal = GameObject.Find(name);
            if (portal != null) { picked = name; break; }
        }
        _runCount++;

        var existing = player.GetComponent<IRSI_WalkTestDriver>();
        if (existing != null) Object.Destroy(existing);

        var driver = player.AddComponent<IRSI_WalkTestDriver>();
        driver.Init(portal != null ? portal.transform.position : player.transform.position + new Vector3(20f, 0f, 0f), picked);
    }
}
