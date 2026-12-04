using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Frames Interior_PlayerHome like the HK room still: perspective corner camera,
/// warm sun + pendant, walkable floor/walls, player scaled to the 3.8m room.
/// Menu: IRSI / Setup Player Home Play
/// </summary>
public static class IRSI_SetupPlayerHomePlay
{
    private const string ScenePath = "Assets/Scenes/Interior_PlayerHome.unity";
    private const string PlayerPrefabPath = "Assets/Art/Prefabs/Player.prefab";
    private const float TargetHeight = 1.65f;
    private const float ExteriorHeight = 4f;

    [MenuItem("IRSI/Debug Interior Walk")]
    public static void DebugWalk()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Enter Play mode first.");
            return;
        }
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null) return;
        var probe = player.GetComponent<IRSI_InteriorWalkProbe>();
        if (probe == null) probe = player.AddComponent<IRSI_InteriorWalkProbe>();
        probe.Begin();
    }

    [MenuItem("IRSI/Setup Player Home Play")]
    public static void Run()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Stop Play mode first.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var room = GameObject.Find("HK_FoldingDesk_Room");
        if (room == null)
        {
            Debug.LogError("[IRSI] HK_FoldingDesk_Room missing in Interior_PlayerHome.");
            return;
        }

        int cols = AddWalkColliders(room);
        EnsureRoomWalls(room);
        HideStrayFloor();
        ApplyRoomMaterials(room);
        SetupLights(room);
        var camPose = SetupCamera(room);
        var spawn = SetupPlayer(room);
        SetupExit(room);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.28f, 0.26f, 0.23f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[IRSI] Player home play ready. colliders={cols} cam={camPose} spawn={spawn}");
    }

    private static int AddWalkColliders(GameObject room)
    {
        int n = 0;
        foreach (var mf in room.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (!ShouldBlock(mf.gameObject.name)) continue;
            if (mf.GetComponent<MeshCollider>() != null) continue;
            var col = mf.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = mf.sharedMesh;
            col.convex = false;
            n++;
        }
        return n;
    }

    private static bool ShouldBlock(string name)
    {
        if (name.Contains("Chair") || name.Contains("Glass") || name.Contains("Neon")
            || name.Contains("Lamp") || name.Contains("Pendant") || name.Contains("Glow")
            || name.Contains("Poster") || name.Contains("Clock") || name.Contains("Cord")
            || name.Contains("Book") || name.Contains("Handle") || name.Contains("Xing")
            || name.Contains("Alarm") || name.Contains("Radio") || name.Contains("Pillow")
            || name.Contains("Duvet") || name.Contains("Pat") || name.Contains("Bar"))
            return false;
        // Open door must stay walk-through. Frames stay solid.
        if (name == "HK_Door" || name.EndsWith("/HK_Door")) return false;
        if (name.Contains("Door") && !name.Contains("Frame") && !name.Contains("Wall")) return false;

        return name.Contains("Floor") || name.Contains("Wall") || name.Contains("Corridor")
            || name.Contains("Bed") || name.Contains("Locker") || name.Contains("Night")
            || name.Contains("DeskCabinet") || name.Contains("DeskBack") || name.Contains("LowTable")
            || name.Contains("Shelf") || name.Contains("Cabinet") || name.Contains("Bookcase");
    }

    /// <summary>
    /// Box walls on the floor footprint. The dollhouse front is open in the mesh,
    /// so without this the player walks out into the void. Door gap is on +X.
    /// </summary>
    private static void EnsureRoomWalls(GameObject room)
    {
        var floor = FindDeep(room.transform, "HK_Floor");
        if (floor == null) return;
        var b = RendererBounds(floor.gameObject);
        var old = GameObject.Find("RoomWalls");
        if (old != null) Object.DestroyImmediate(old);

        const float h = 2.4f;
        const float t = 0.12f;
        float doorHalf = 0.45f;
        var root = new GameObject("RoomWalls");
        root.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);

        void Wall(string name, Vector3 localPos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        float hx = b.extents.x;
        float hz = b.extents.z;
        var door = FindDeep(room.transform, "HK_Door");
        Vector3 doorAt = door != null
            ? door.position - new Vector3(b.center.x, 0f, b.center.z)
            : new Vector3(hx, 0f, 0f);
        bool gapOnX = Mathf.Abs(doorAt.x) >= Mathf.Abs(doorAt.z);
        float gapAlong = gapOnX ? doorAt.z : doorAt.x;
        float span = gapOnX ? hz : hx;
        float side = Mathf.Max(0.15f, span - doorHalf);
        float gapPos = Mathf.Clamp(gapAlong, -(span - side), span - side);

        if (gapOnX)
        {
            float x = doorAt.x >= 0f ? hx : -hx;
            Wall("Wall_SolidZ+", new Vector3(0f, h * 0.5f, hz), new Vector3(b.size.x, h, t));
            Wall("Wall_SolidZ-", new Vector3(0f, h * 0.5f, -hz), new Vector3(b.size.x, h, t));
            Wall("Wall_SolidX", new Vector3(-x, h * 0.5f, 0f), new Vector3(t, h, b.size.z));
            Wall("Wall_DoorA", new Vector3(x, h * 0.5f, gapPos + doorHalf + side * 0.5f), new Vector3(t, h, side));
            Wall("Wall_DoorB", new Vector3(x, h * 0.5f, gapPos - doorHalf - side * 0.5f), new Vector3(t, h, side));
        }
        else
        {
            float z = doorAt.z >= 0f ? hz : -hz;
            Wall("Wall_SolidX+", new Vector3(hx, h * 0.5f, 0f), new Vector3(t, h, b.size.z));
            Wall("Wall_SolidX-", new Vector3(-hx, h * 0.5f, 0f), new Vector3(t, h, b.size.z));
            Wall("Wall_SolidZ", new Vector3(0f, h * 0.5f, -z), new Vector3(b.size.x, h, t));
            Wall("Wall_DoorA", new Vector3(gapPos + doorHalf + side * 0.5f, h * 0.5f, z), new Vector3(side, h, t));
            Wall("Wall_DoorB", new Vector3(gapPos - doorHalf - side * 0.5f, h * 0.5f, z), new Vector3(side, h, t));
        }
    }

    private static void HideStrayFloor()
    {
        var stray = GameObject.Find("Floor");
        if (stray != null && stray.name == "Floor")
            stray.SetActive(false);
    }

    private static void SetupLights(GameObject room)
    {
        Light dir = null;
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l.type == LightType.Directional) { dir = l; break; }
        }
        if (dir == null)
        {
            var go = new GameObject("Directional Light");
            dir = go.AddComponent<Light>();
            dir.type = LightType.Directional;
        }
        dir.color = new Color(1f, 0.92f, 0.8f);
        dir.intensity = 0.22f;
        dir.shadows = LightShadows.Soft;
        dir.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        // Imported Blender lights (energy 55) blow the room out to white.
        foreach (var extra in Object.FindObjectsOfType<Light>())
        {
            if (extra == dir) continue;
            if (extra.gameObject.name == "HK_PendantLight") continue;
            if (extra.intensity > 1.2f || extra.type == LightType.Point || extra.type == LightType.Spot || extra.type == LightType.Area)
                extra.gameObject.SetActive(false);
        }

        var pendant = FindDeep(room.transform, "HK_PGlow")
                      ?? FindDeep(room.transform, "HK_Pendant")
                      ?? FindDeep(room.transform, "HK_LampShade");
        var existing = GameObject.Find("HK_PendantLight");
        if (existing != null) Object.DestroyImmediate(existing);
        var lightGo = new GameObject("HK_PendantLight");
        if (pendant != null) lightGo.transform.position = pendant.position;
        else lightGo.transform.position = RoomBounds(room).center + Vector3.up * 1.6f;
        var point = lightGo.AddComponent<Light>();
        point.type = LightType.Point;
        point.color = new Color(1f, 0.88f, 0.65f);
        point.intensity = 0.4f;
        point.range = 4.5f;
        point.shadows = LightShadows.Soft;
    }

    private static Vector3 SetupCamera(GameObject room)
    {
        var floor = FindDeep(room.transform, "HK_Floor");
        var back = FindDeep(room.transform, "HK_WallBack");
        Bounds fb = floor != null ? RendererBounds(floor.gameObject) : RoomBounds(room);
        Vector3 center = fb.center;
        Vector3 look = center + Vector3.up * 0.35f;

        Vector3 away = Vector3.forward;
        if (back != null)
        {
            var bb = RendererBounds(back.gameObject);
            away = center - bb.center;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            away.Normalize();
        }

        // Back off the open side so the whole room (lamp, desk, bed) stays in frame.
        float reach = Mathf.Max(fb.size.x, fb.size.z) * 1.15f;
        Vector3 camPos = center + away * reach + Vector3.up * 2.6f;

        var cam = Camera.main;
        if (cam == null)
        {
            var go = GameObject.Find("Main Camera");
            if (go != null) cam = go.GetComponent<Camera>();
        }
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        var follow = cam.GetComponent<MainIslandCameraFollow>();
        if (follow != null) Object.DestroyImmediate(follow);

        var interior = cam.GetComponent<InteriorRoomCamera>();
        if (interior == null) interior = cam.gameObject.AddComponent<InteriorRoomCamera>();
        var so = new SerializedObject(interior);
        so.FindProperty("holdPosition").vector3Value = camPos;
        so.FindProperty("lookPoint").vector3Value = look;
        so.FindProperty("fieldOfView").floatValue = 48f;
        so.FindProperty("background").colorValue = new Color(0.93f, 0.88f, 0.82f);
        so.ApplyModifiedPropertiesWithoutUndo();

        cam.orthographic = false;
        cam.fieldOfView = 48f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.93f, 0.88f, 0.82f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 80f;
        cam.transform.position = camPos;
        cam.transform.LookAt(look);
        return camPos;
    }

    private static Vector3 SetupPlayer(GameObject room)
    {
        var floor = FindDeep(room.transform, "HK_Floor");
        Bounds fb = floor != null ? RendererBounds(floor.gameObject) : RoomBounds(room);
        // Stand in the open middle, clear of the desk (desk sits toward -Y in Blender).
        Vector3 pos = new Vector3(fb.center.x, fb.max.y + 0.02f, fb.center.z);

        var spawn = GameObject.Find("Spawn_PlayerHome");
        if (spawn == null) spawn = new GameObject("Spawn_PlayerHome");
        spawn.transform.position = pos + Vector3.up * 0.05f;

        float scale = TargetHeight / ExteriorHeight;
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[IRSI] Missing player prefab.");
                return pos;
            }
            player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.name = "Player";
            player.tag = "Player";
        }

        player.transform.localScale = Vector3.one * scale;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.position = pos;
        player.transform.rotation = Quaternion.identity;
        if (cc != null) cc.enabled = true;

        var so = new SerializedObject(player.GetComponent<PlayerMovement>());
        var speed = so.FindProperty("moveSpeed");
        var sprint = so.FindProperty("sprintSpeed");
        if (speed != null) speed.floatValue = 1.5f;
        if (sprint != null) sprint.floatValue = 2.4f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return pos;
    }

    private static void SetupExit(GameObject room)
    {
        var door = FindDeep(room.transform, "HK_Door") ?? FindDeep(room.transform, "HK_DoorFrame_T");
        var end = FindDeep(room.transform, "HK_Corridor_End");
        Vector3 pos;
        if (door != null) pos = door.position + Vector3.up * 0.2f;
        else if (end != null) pos = end.position;
        else pos = RoomBounds(room).center;

        var go = GameObject.Find("HomeExit");
        if (go == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "HomeExit";
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        }
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = new Vector3(1.1f, 2.2f, 1.1f);
        var col = go.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
        if (go.GetComponent<BuildingExitTrigger>() == null)
            go.AddComponent<BuildingExitTrigger>();
    }

    private static void ApplyRoomMaterials(GameObject room)
    {
        string texDir = "Assets/Models/HKDeskRoom/Textures/";
        Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + file);
        var floor = MakeMat("HK_FloorLit", Tex("hk_floor_tiles.png"), new Color(0.75f, 0.86f, 0.8f));
        var wall = MakeMat("HK_WallLit", Tex("hk_wall.png"), new Color(0.93f, 0.9f, 0.84f));
        var woodL = MakeMat("HK_WoodLightLit", Tex("hk_wood_light.png"), new Color(0.62f, 0.42f, 0.24f));
        var woodD = MakeMat("HK_WoodDarkLit", Tex("hk_wood_dark.png"), new Color(0.32f, 0.2f, 0.1f));
        var metal = MakeMat("HK_MetalLit", Tex("hk_locker_metal.png"), new Color(0.45f, 0.5f, 0.48f));
        var fabric = MakeMat("HK_FabricLit", Tex("hk_seat_fabric.png"), new Color(0.85f, 0.62f, 0.28f));
        var bed = MakeMat("HK_BeddingLit", Tex("hk_bedding.png"), new Color(0.75f, 0.86f, 0.78f));
        var green = MakeMat("HK_GreenLit", null, new Color(0.16f, 0.42f, 0.28f));

        foreach (var r in room.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name.ToLowerInvariant();
            Material m = null;
            if (n.Contains("floor") || n.Contains("tile")) m = floor;
            else if (n.Contains("wall") || n.Contains("ceil") || n.Contains("corridor")) m = wall;
            else if (n.Contains("bed") || n.Contains("mattress") || n.Contains("duvet") || n.Contains("pillow")) m = bed;
            else if (n.Contains("locker") || n.Contains("metal") || n.Contains("handle")) m = metal;
            else if (n.Contains("seat") || n.Contains("cushion") || n.Contains("chair")) m = fabric;
            else if (n.Contains("pendant") || n.Contains("lampshade") || n == "hk_green") m = green;
            else if (n.Contains("desk") || n.Contains("wood") || n.Contains("door") || n.Contains("night")
                     || n.Contains("table") || n.Contains("shelf") || n.Contains("cabinet")) m = woodL;
            else if (n.Contains("frame")) m = woodD;
            if (m != null) r.sharedMaterial = m;
        }
        AssetDatabase.SaveAssets();
    }

    private static Material MakeMat(string name, Texture2D albedo, Color fallback)
    {
        string dir = "Assets/Models/HKDeskRoom/Materials";
        if (!AssetDatabase.IsValidFolder(dir))
            AssetDatabase.CreateFolder("Assets/Models/HKDeskRoom", "Materials");
        string path = dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find("Standard");
        if (albedo != null)
        {
            m.mainTexture = albedo;
            m.color = Color.white;
        }
        else m.color = fallback;
        m.SetFloat("_Glossiness", 0.15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    private static Bounds RendererBounds(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }

    private static Bounds RoomBounds(GameObject room)
    {
        return RendererBounds(room);
    }
}
