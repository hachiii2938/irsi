using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Imports Blender-exported island FBX (MainIsland / Island2Diorama / DistantIslands)
/// into exterior scenes AT THE ORIGINAL Blender world layout — no centering, no
/// normalization. Every exterior scene contains ALL islands so the others are
/// visible in the distance; only the scene's own island gets colliders + triggers.
/// Menu: IRSI > Import Blender Islands
/// </summary>
public static class IRSI_ImportBlenderIslands
{
    private const string ModelsFolder = "Assets/Models/Islands";
    private const string MainFbxPath = ModelsFolder + "/MainIsland.fbx";
    private const string Island2FbxPath = ModelsFolder + "/Island2Diorama.fbx";
    private const string DistantFbxPath = ModelsFolder + "/DistantIslands.fbx";
    private const float ModelScale = 2f; // uniform, matches the 4m player; relative layout unchanged

    [MenuItem("IRSI/Import Blender Islands")]
    public static void Run()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Stop Play mode first.");
            return;
        }

        AssetDatabase.Refresh();
        ConfigureFbx(MainFbxPath);
        ConfigureFbx(Island2FbxPath);
        ConfigureFbx(DistantFbxPath);
        FixEmissionMaterials();

        SetupMainIslandScene();
        SetupIsland2Scene();
        SetupGreyboxScene("Assets/Scenes/Island1SchoolExterior.unity", "island1");
        SetupGreyboxScene("Assets/Scenes/Island3CityExterior.unity", "island3");

        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("[IRSI] Blender islands imported at ORIGINAL layout (diorama in every scene).");
    }

    // ---------- FBX import settings + materials ----------

    private static void ConfigureFbx(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("[IRSI] Missing FBX: " + path);
            return;
        }
        importer.useFileScale = true;
        importer.globalScale = 1f;
        EditorUtility.SetDirty(importer);
        importer.SaveAndReimport();
    }

    private static readonly Dictionary<string, Material> EmissionOverrides =
        new Dictionary<string, Material>();

    private static void FixEmissionMaterials()
    {
        string[] tokens = { "glow", "neon", "lamp", "warm", "_fx", "water", "flower", "lantern" };
        Directory.CreateDirectory(ModelsFolder + "/Materials");
        EmissionOverrides.Clear();

        foreach (var fbx in new[] { MainFbxPath, Island2FbxPath, DistantFbxPath })
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                if (!(asset is Material imported)) continue;
                var n = imported.name.ToLowerInvariant();
                bool hit = false;
                foreach (var t in tokens)
                    if (n.Contains(t)) { hit = true; break; }
                if (!hit || EmissionOverrides.ContainsKey(imported.name)) continue;

                var baseCol = imported.HasProperty("_Color") ? imported.color : Color.white;
                var mat = new Material(Shader.Find("Standard"))
                {
                    name = imported.name,
                    color = baseCol
                };
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetColor("_EmissionColor", baseCol * 2.0f);
                var path = ModelsFolder + "/Materials/" + imported.name + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                    AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mat, path);
                EmissionOverrides[imported.name] = mat;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[IRSI] Emission overrides: " + EmissionOverrides.Count);
    }

    private static void ApplyEmissionOverrides(GameObject inst)
    {
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && EmissionOverrides.TryGetValue(mats[i].name, out var ov))
                {
                    mats[i] = ov;
                    changed = true;
                }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    // ---------- instantiation ----------

    private static GameObject SpawnFbx(string fbxPath, string name, Vector3 offset)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null)
        {
            Debug.LogWarning("[IRSI] Cannot load " + fbxPath);
            return null;
        }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        inst.name = name;
        inst.transform.position = offset;
        inst.transform.rotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one * ModelScale;
        ApplyEmissionOverrides(inst);
        return inst;
    }

    private static void DestroyIfExists(params string[] names)
    {
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    /// <summary>Spawns all three island FBX into the open scene at the same offset.</summary>
    private static void SpawnDiorama(Vector3 offset, out GameObject main, out GameObject island2, out GameObject distant)
    {
        main = SpawnFbx(MainFbxPath, "BlenderMainIsland", offset);
        island2 = SpawnFbx(Island2FbxPath, "BlenderIsland2", offset);
        distant = SpawnFbx(DistantFbxPath, "BlenderDistantIslands", offset);
    }

    // ---------- Scene: MainIsland (playable) ----------

    private static void SetupMainIslandScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        DestroyIfExists("MainIsland", "BlenderMainIsland", "BlenderIsland2", "BlenderDistantIslands", "EnvironmentDressing");

        SpawnDiorama(Vector3.zero, out var main, out _, out _);
        if (main == null) return;

        // playable: colliders on walkable + building + portals of THIS island only
        AddMeshColliders(main, "RoundIsland_Base", "TailorShop_Building", "Path_", "Portal_");

        MovePortalTrigger("Portal_School", "Portal_Cyan", main);
        MovePortalTrigger("Portal_Home", "Portal_Gold", main);
        MovePortalTrigger("Portal_City", "Portal_Pink", main);

        // player spawn: hub plaza = RoundIsland_Base bounds center, on its top surface
        var round = FindChild(main, "RoundIsland_Base");
        if (round != null)
        {
            var b = CalcBounds(round);
            var spawn = new Vector3(b.center.x, b.max.y + 0.1f, b.center.z);
            var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            if (player != null) player.transform.position = spawn;
            Debug.Log("[IRSI] MainIsland player spawn: " + spawn);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- Scene: Island2HomeExterior (playable) ----------

    private static void SetupIsland2Scene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Island2HomeExterior.unity", OpenSceneMode.Single);
        DestroyIfExists("IslandGround", "PlayerHome", "NeighborHouse", "Park",
            "BlenderMainIsland", "BlenderIsland2", "BlenderDistantIslands", "EnvironmentDressing");

        SpawnDiorama(Vector3.zero, out var main, out var island2, out _);
        if (island2 == null) return;

        AddMeshColliders(island2, "I2_Platform", "Building_", "Portal_I2", "Food_Stall");

        var platform = FindChild(island2, "I2_Platform");
        var pb = platform != null ? CalcBounds(platform) : CalcBounds(island2);
        var platformTopCenter = new Vector3(pb.center.x, pb.max.y, pb.center.z);

        // PlayerHome entrance -> Building_Beige door (faces platform center)
        var beige = FindChild(island2, "Building_Beige");
        var entrance = GameObject.Find("PlayerHome_Entrance");
        if (beige != null && entrance != null)
        {
            var b = CalcBounds(beige);
            var toCenter = new Vector3(pb.center.x - b.center.x, 0f, pb.center.z - b.center.z).normalized;
            var door = b.center + toCenter * (Mathf.Max(b.extents.x, b.extents.z) + 0.3f);
            door.y = platformTopCenter.y + 1f;
            entrance.transform.position = door;
            var spawnPH = GameObject.Find("Spawn_PlayerHome");
            if (spawnPH != null)
                spawnPH.transform.position = door + toCenter * 2f;
        }

        // Ferry trigger -> platform edge nearest the main island
        var ferry = GameObject.Find("FerryToMainIsland");
        if (ferry != null && main != null)
        {
            var mainCenter = CalcBounds(main).center;
            var dir = new Vector3(mainCenter.x - pb.center.x, 0f, mainCenter.z - pb.center.z).normalized;
            float r = Mathf.Max(pb.extents.x, pb.extents.z) - 1f;
            ferry.transform.position = platformTopCenter + dir * r + Vector3.up * 1f;
        }

        MoveIfExists("Spawn_HubArrival", platformTopCenter + Vector3.up * 0.1f);
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player != null) player.transform.position = platformTopCenter + Vector3.up * 0.1f;
        Debug.Log("[IRSI] Island2 platform top center: " + platformTopCenter);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- Scenes: Island1 / Island3 (greybox playable, real islands as distant view) ----------

    private static void SetupGreyboxScene(string scenePath, string ownRockName)
    {
        if (!File.Exists(scenePath)) return;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        DestroyIfExists("BlenderMainIsland", "BlenderIsland2", "BlenderDistantIslands");

        // anchor: place the diorama so THIS island's rock would sit at the greybox ground
        var ground = GameObject.Find("IslandGround") ?? GameObject.Find("Ground");
        var anchor = ground != null ? ground.transform.position : Vector3.zero;

        // rock position comes from the FBX at identity (Unity axes), then offset everything
        var probe = SpawnFbx(DistantFbxPath, "BlenderDistantIslands", Vector3.zero);
        Vector3 offset = Vector3.zero;
        if (probe != null)
        {
            var rock = FindChild(probe, ownRockName);
            if (rock != null)
                offset = anchor - CalcBounds(rock).center;
            Object.DestroyImmediate(probe);
        }

        SpawnDiorama(offset, out _, out _, out var distant);
        // hide this scene's own rock — the greybox ground represents it
        if (distant != null)
        {
            var rock = FindChild(distant, ownRockName);
            if (rock != null) rock.SetActive(false);
        }
        Debug.Log($"[IRSI] {scenePath}: diorama offset = {offset}");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------- Diorama camera ----------

    /// <summary>
    /// Applies the orthographic high-diagonal diorama camera to every exterior scene.
    /// Offset (+X,+Y,+Z) frames the tailor shop back-left, Cyan portal front-left,
    /// Gold front-right — matching the reference art. Interiors keep the default
    /// perspective follow (runtime-added component, untouched).
    /// </summary>
    [MenuItem("IRSI/Apply Diorama Camera")]
    public static void ApplyDioramaCamera()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Stop Play mode first.");
            return;
        }
        var scenes = new[]
        {
            "Assets/Scenes/MainIslandScene.unity",
            "Assets/Scenes/Island1SchoolExterior.unity",
            "Assets/Scenes/Island2HomeExterior.unity",
            "Assets/Scenes/Island3CityExterior.unity",
        };
        foreach (var path in scenes)
        {
            if (!File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var cam = Camera.main;
            if (cam == null)
            {
                foreach (var c in Object.FindObjectsOfType<Camera>())
                    if (c.gameObject.activeInHierarchy) { cam = c; break; }
            }
            if (cam == null) { Debug.LogWarning("[IRSI] No camera in " + path); continue; }

            var follow = cam.GetComponent<MainIslandCameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<MainIslandCameraFollow>();
            var so = new SerializedObject(follow);
            so.FindProperty("offset").vector3Value = new Vector3(10f, 14f, 10f);
            so.FindProperty("lookAtOffset").vector3Value = new Vector3(0f, 2f, 0f);
            so.FindProperty("smoothTime").floatValue = 0.15f;
            so.FindProperty("applyOrthographic").boolValue = true;
            so.FindProperty("orthoSize").floatValue = 13f;
            so.FindProperty("backgroundColor").colorValue = new Color(0.85f, 0.82f, 0.76f);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Also write the Camera component + transform so edit-mode / first-frame match Play.
            cam.orthographic = true;
            cam.orthographicSize = 13f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.85f, 0.82f, 0.76f);
            cam.farClipPlane = 500f;
            var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
            var focus = player != null ? player.transform.position : Vector3.zero;
            cam.transform.position = focus + new Vector3(10f, 14f, 10f);
            cam.transform.LookAt(focus + new Vector3(0f, 2f, 0f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[IRSI] Diorama camera set in " + scene.name);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
    }

    // ---------- helpers ----------

    private static void MoveIfExists(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (go != null) go.transform.position = pos;
    }

    private static void MovePortalTrigger(string triggerName, string modelChildName, GameObject inst)
    {
        var trig = GameObject.Find(triggerName);
        var target = FindChild(inst, modelChildName);
        if (trig == null || target == null)
        {
            Debug.LogWarning("[IRSI] MovePortalTrigger missing: " + triggerName + " / " + modelChildName);
            return;
        }
        trig.transform.position = target.transform.position + Vector3.up * 1.2f;
    }

    private static void AddMeshColliders(GameObject root, params string[] prefixes)
    {
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            foreach (var p in prefixes)
            {
                if (!mf.gameObject.name.StartsWith(p)) continue;
                if (mf.sharedMesh == null) break;
                var col = mf.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = mf.sharedMesh;
                break;
            }
        }
    }

    private static GameObject FindChild(GameObject root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t.gameObject;
        return null;
    }

    private static Bounds CalcBounds(GameObject go)
    {
        var rends = go.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b;
    }
}
