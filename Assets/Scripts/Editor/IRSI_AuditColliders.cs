using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Audits non-trigger colliders in exterior scenes to find walk-blocking geometry
/// (step-like lips, portal base tiers), and hides legacy greybox portal visuals
/// that overlap the real Blender portals.
/// Menus: IRSI > Audit Walk Blocking Colliders / Hide Legacy Portal Meshes
/// </summary>
public static class IRSI_AuditColliders
{
    [MenuItem("IRSI/Audit Walk Blocking Colliders")]
    public static void Audit()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Collider audit: " + EditorSceneManager.GetActiveScene().name + " ===");
        var cols = Object.FindObjectsOfType<Collider>();
        int n = 0;
        foreach (var col in cols)
        {
            if (!col.enabled || col.isTrigger) continue;
            var b = col.bounds;
            sb.AppendLine($"[COL] {Path(col.transform)} | {col.GetType().Name} | " +
                          $"min=({b.min.x:F1},{b.min.y:F2},{b.min.z:F1}) max=({b.max.x:F1},{b.max.y:F2},{b.max.z:F1}) sizeY={b.size.y:F2}");
            n++;
        }
        sb.AppendLine("total blocking colliders: " + n);
        var outPath = "Screenshots/collider_audit_" + EditorSceneManager.GetActiveScene().name + ".txt";
        System.IO.Directory.CreateDirectory("Screenshots");
        System.IO.File.WriteAllText(outPath, sb.ToString());
        Debug.Log("[IRSI] Collider audit written: " + outPath + " (" + n + " colliders)");
    }

    [MenuItem("IRSI/Remove Path MeshColliders")]
    public static void RemovePathColliders()
    {
        int n = 0;
        foreach (var col in Object.FindObjectsOfType<MeshCollider>())
        {
            if (!col.gameObject.name.StartsWith("Path_")) continue;
            Object.DestroyImmediate(col);
            n++;
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[IRSI] Removed Path_ MeshColliders: " + n + " in " + scene.name);
    }

    /// <summary>
    /// Expands walk surfaces to cover the full island tops and installs invisible
    /// 8-segment edge barriers so the player cannot walk off and fall.
    /// Covers MainIsland, Island2, and greybox Island1/3.
    /// </summary>
    [MenuItem("IRSI/Fix Island Walk Bounds")]
    public static void FixIslandWalkBounds()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Stop Play mode first.");
            return;
        }

        SetupMainIslandBounds();
        SetupIsland2Bounds();
        SetupGreyboxBounds("Assets/Scenes/Island1SchoolExterior.unity", "EdgeBarrier_Island1");
        SetupGreyboxBounds("Assets/Scenes/Island3CityExterior.unity", "EdgeBarrier_Island3");

        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        Debug.Log("[IRSI] Island walk bounds + edge barriers applied to all exterior scenes.");
    }

    [MenuItem("IRSI/Fix MainIsland Walk Surface")]
    public static void FixMainIslandWalkSurface()
    {
        SetupMainIslandBounds();
    }

    [MenuItem("IRSI/Fix Island2 Walk Surface")]
    public static void FixIsland2WalkSurface()
    {
        SetupIsland2Bounds();
    }

    private static void SetupMainIslandBounds()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);

        // Strip rocky MeshColliders that cause crevice falls.
        foreach (var t in Object.FindObjectsOfType<Transform>())
        {
            if (t.name != "RoundIsland_Base") continue;
            foreach (var col in t.GetComponents<Collider>())
                Object.DestroyImmediate(col);
        }
        foreach (var col in Object.FindObjectsOfType<MeshCollider>())
        {
            if (col.gameObject.name.StartsWith("Path_"))
                Object.DestroyImmediate(col);
        }

        // Diameter 72 covers the circular grass + path tips.
        const float topY = -1.0f;
        const float thickness = 0.5f;
        var center = new Vector3(1.45f, topY - thickness * 0.5f, -2.7f);
        var size = new Vector3(72f, thickness, 72f);
        RebuildWalkSurface("WalkSurface_MainIsland", center, size);
        RebuildEdgeBox("EdgeBarrier_MainIsland", center, size, topY);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[IRSI] MainIsland walk bounds center={center} size={size}");
    }

    private static void SetupIsland2Bounds()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Island2HomeExterior.unity", OpenSceneMode.Single);

        foreach (var t in Object.FindObjectsOfType<Transform>())
        {
            if (t.name != "I2_Platform") continue;
            foreach (var col in t.GetComponents<Collider>())
                Object.DestroyImmediate(col);
        }

        const float topY = 42.72f;
        const float thickness = 0.5f;
        var center = new Vector3(61.3f, topY - thickness * 0.5f, -45.0f);
        var size = new Vector3(52f, thickness, 52f);
        RebuildWalkSurface("WalkSurface_Island2", center, size);
        RebuildEdgeBox("EdgeBarrier_Island2", center, size, topY);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[IRSI] Island2 walk bounds center={center} size={size}");
    }

    private static void SetupGreyboxBounds(string scenePath, string barrierName)
    {
        if (!System.IO.File.Exists(scenePath)) return;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var ground = GameObject.Find("IslandGround") ?? GameObject.Find("Ground");
        if (ground == null)
        {
            Debug.LogWarning("[IRSI] No IslandGround in " + scenePath);
            return;
        }

        var rend = ground.GetComponent<Renderer>();
        Bounds b;
        if (rend != null) b = rend.bounds;
        else
        {
            var col = ground.GetComponent<Collider>();
            b = col != null ? col.bounds : new Bounds(ground.transform.position, new Vector3(40f, 1f, 40f));
        }

        float topY = b.max.y;
        float hx = Mathf.Max(b.extents.x, 15f);
        float hz = Mathf.Max(b.extents.z, 15f);
        var center = new Vector3(b.center.x, topY - 0.25f, b.center.z);
        RebuildEdgeBox(barrierName, center, new Vector3(hx * 2f, 0.5f, hz * 2f), topY);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[IRSI] Greybox edge barrier '{barrierName}' size=({hx * 2f:F1}, {hz * 2f:F1}) topY={topY:F2}");
    }

    private static void RebuildWalkSurface(string name, Vector3 center, Vector3 size)
    {
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);

        var go = new GameObject(name);
        go.transform.position = center;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        var box = go.AddComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = size;
    }

    /// <summary>
    /// Four invisible walls forming a box just inside the walk-surface perimeter.
    /// Axis-aligned so there are no corner gaps for the CharacterController to slip through.
    /// </summary>
    private static void RebuildEdgeBox(string name, Vector3 floorCenter, Vector3 floorSize, float topY)
    {
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);

        const float wallHeight = 6f;
        const float wallThickness = 2f;
        const float inset = 1f; // keep player on the floor, short of the lip
        float halfX = floorSize.x * 0.5f - inset;
        float halfZ = floorSize.z * 0.5f - inset;

        var root = new GameObject(name);
        root.transform.position = new Vector3(floorCenter.x, topY, floorCenter.z);
        root.transform.rotation = Quaternion.identity;

        // name, local offset from root, size
        var walls = new[]
        {
            ("Wall_E", new Vector3( halfX, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, floorSize.z)),
            ("Wall_W", new Vector3(-halfX, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, floorSize.z)),
            ("Wall_N", new Vector3(0f, wallHeight * 0.5f,  halfZ), new Vector3(floorSize.x, wallHeight, wallThickness)),
            ("Wall_S", new Vector3(0f, wallHeight * 0.5f, -halfZ), new Vector3(floorSize.x, wallHeight, wallThickness)),
        };
        foreach (var (wname, offset, size) in walls)
        {
            var wall = new GameObject(wname);
            wall.transform.SetParent(root.transform, false);
            wall.transform.localPosition = offset;
            wall.transform.localRotation = Quaternion.identity;
            var box = wall.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
        }
    }

    /// <summary>
    /// Blender portal arches are visual-only; their MeshColliders sit in front of the
    /// travel triggers and block the player from walking into the glow. Strip them.
    /// Buildings keep their MeshColliders.
    /// </summary>
    [MenuItem("IRSI/Remove Portal MeshColliders")]
    public static void RemovePortalMeshColliders()
    {
        int n = 0;
        foreach (var col in Object.FindObjectsOfType<MeshCollider>())
        {
            var name = col.gameObject.name;
            if (!(name.StartsWith("Portal_") || name.StartsWith("Portal_I2"))) continue;
            Object.DestroyImmediate(col);
            n++;
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[IRSI] Removed Portal MeshColliders: " + n + " in " + scene.name);
    }

    [MenuItem("IRSI/Hide Legacy Portal Meshes")]
    public static void HideLegacyPortalMeshes()
    {
        // Legacy greybox trigger objects whose visuals now overlap the real Blender portals/doors.
        string[] names = { "Portal_School", "Portal_Home", "Portal_City", "FerryToMainIsland", "PlayerHome_Entrance" };
        int n = 0;
        foreach (var name in names)
        {
            var go = GameObject.Find(name);
            if (go == null) continue;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && r.enabled) { r.enabled = false; n++; }
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && r == null) { } // nothing
        }
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[IRSI] Hid legacy portal meshes: " + n + " in " + scene.name);
    }

    private static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
