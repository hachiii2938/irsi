#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Faithful import: Blender room as-is into Interior_PlayerHome.
/// No layout fit, no hinge rebuild. Menu: IRSI / Import HK Desk Room Faithful
/// </summary>
public static class IRSI_ImportHKDeskRoomFaithful
{
    private const string GlbPath = "Assets/Models/HKDeskRoom/HK_FoldingDesk_Room.glb";
    private const string FbxFallback = "Assets/Models/HKDeskRoom/HK_FoldingDesk_Room.fbx";
    private const string InteriorPath = "Assets/Scenes/Interior_PlayerHome.unity";
    private const string InstanceName = "HK_FoldingDesk_Room";

    [MenuItem("IRSI/Import HK Desk Room Faithful")]
    public static void ImportFaithful()
    {
        string assetPath = File.Exists(GlbPath) ? GlbPath : FbxFallback;
        if (!File.Exists(assetPath))
        {
            Debug.LogError("[IRSI] Missing room asset: " + GlbPath);
            return;
        }

        // Ensure .glb uses glTFast (not DefaultImporter from early meta)
        if (assetPath.EndsWith(".glb"))
        {
            var meta = assetPath + ".meta";
            if (File.Exists(meta) && File.ReadAllText(meta).Contains("DefaultImporter"))
            {
                File.Delete(meta);
                AssetDatabase.Refresh();
            }
        }
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

        GameObject prefab = null;
        var all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        foreach (var a in all)
        {
            if (a is GameObject go && go.transform.parent == null)
            {
                // Prefer root scene object / main prefab
                prefab = go;
                break;
            }
        }
        if (prefab == null)
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

        if (prefab == null)
        {
            // Fallback: textured FBX rematerialized from Textures/
            Debug.LogWarning("[IRSI] glb not loadable yet — falling back to FBX + texture remap");
            assetPath = FbxFallback;
            RematerializeFbx(assetPath);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }
        if (prefab == null)
        {
            Debug.LogError("[IRSI] Failed to load room asset");
            return;
        }

        var scene = EditorSceneManager.OpenScene(InteriorPath, OpenSceneMode.Single);

        // Strip non-Blender placeholders
        string[] hideNames =
        {
            "Floor", "HomeInteriorDressing", "Background", "PlainWardrobe", "PlainDesk",
            "RealProp_Flag", "RealProp_Book", "ProtectiveShield", "DeskSitPose",
            "ExternalGazeDemo", "ExitDoor"
        };
        foreach (var n in hideNames)
        {
            var go = GameObject.Find(n);
            if (go != null) go.SetActive(false);
        }

        // Remove any Player left in this scene (including missing prefab stubs)
        foreach (var p in Object.FindObjectsOfType<PlayerMovement>())
            Object.DestroyImmediate(p.gameObject);
        try
        {
            foreach (var t in GameObject.FindGameObjectsWithTag("Player"))
                Object.DestroyImmediate(t);
        }
        catch (UnityException) { }

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name.StartsWith("Player") || root.name.Contains("Missing Prefab"))
                Object.DestroyImmediate(root);
        }

        var old = GameObject.Find(InstanceName);
        if (old != null) Object.DestroyImmediate(old);

        var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        room.name = InstanceName;
        // Identity transform — do not fit/move layout
        room.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        room.transform.localScale = Vector3.one;
        ApplyTextureMaterials(room);

        // Camera only: match HK_Cam if present
        var hkCam = FindDeep(room.transform, "HK_Cam");
        var main = Camera.main;
        if (main == null)
        {
            var camGo = GameObject.Find("Main Camera");
            if (camGo != null) main = camGo.GetComponent<Camera>();
        }
        if (main != null && hkCam != null)
        {
            var follow = main.GetComponent<MainIslandCameraFollow>();
            if (follow != null) follow.enabled = false;
            main.transform.SetPositionAndRotation(hkCam.position, hkCam.rotation);
            var srcCam = hkCam.GetComponent<Camera>();
            if (srcCam != null)
            {
                main.fieldOfView = srcCam.fieldOfView;
                main.nearClipPlane = srcCam.nearClipPlane;
                main.farClipPlane = srcCam.farClipPlane;
            }
            // Disable imported camera so only Main Camera renders
            if (srcCam != null) srcCam.enabled = false;
        }

        // Lightweight interaction only (no mesh edits): wire hinge + chair if empties exist
        WireDeskFoldOnly(room);
        WireChairSitOnly(room);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = room;
        Debug.Log("[IRSI] Faithful HK desk room imported from " + assetPath);
    }

    private static void WireDeskFoldOnly(GameObject room)
    {
        var hinge = FindDeep(room.transform, "Imp_DeskHinge")
                    ?? FindDeep(room.transform, "DeskHingePivot");
        var hostTr = FindDeep(room.transform, "Imp_FoldingDesk")
                     ?? FindDeep(room.transform, "DeskRoot")
                     ?? room.transform;
        var fold = hostTr.GetComponent<DeskFoldController>();
        if (fold == null) fold = hostTr.gameObject.AddComponent<DeskFoldController>();
        var so = new SerializedObject(fold);
        if (hinge != null) so.FindProperty("hinge").objectReferenceValue = hinge;
        so.FindProperty("openLocalEuler").vector3Value = Vector3.zero;
        so.FindProperty("closedLocalEuler").vector3Value = new Vector3(90f, 0f, 0f);
        so.FindProperty("foldSeconds").floatValue = 0.28f;
        so.FindProperty("startOpen").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (hostTr.GetComponent<Collider>() == null)
        {
            var box = hostTr.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.8f, 0f);
            box.size = new Vector3(1.5f, 1.6f, 1.5f);
        }
    }

    private static void WireChairSitOnly(GameObject room)
    {
        var chair = FindDeep(room.transform, "Imp_Chair");
        if (chair == null) return;
        var sit = chair.GetComponent<ChairSitController>();
        if (sit == null) sit = chair.gameObject.AddComponent<ChairSitController>();
        var fold = room.GetComponentInChildren<DeskFoldController>(true);
        var hkCam = FindDeep(room.transform, "HK_Cam");
        var so = new SerializedObject(sit);
        so.FindProperty("deskFold").objectReferenceValue = fold;
        if (hkCam != null) so.FindProperty("sitCameraPose").objectReferenceValue = hkCam;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (chair.GetComponent<Collider>() == null)
        {
            var box = chair.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(0.55f, 0.9f, 0.55f);
        }
    }

    private static void RematerializeFbx(string fbxPath)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer != null)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
            importer.SaveAndReimport();
        }

        // Build Lit materials from Textures folder and assign by mesh/material name hints
        string texDir = "Assets/Models/HKDeskRoom/Textures";
        var matDir = "Assets/Models/HKDeskRoom/Materials";
        if (!AssetDatabase.IsValidFolder(matDir))
            AssetDatabase.CreateFolder("Assets/Models/HKDeskRoom", "Materials");

        Texture2D LoadTex(string file)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/" + file);
        }

        Material MakeMat(string name, Texture2D albedo, Color fallback)
        {
            string path = matDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit");
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (albedo != null) m.mainTexture = albedo;
            else m.color = fallback;
            EditorUtility.SetDirty(m);
            return m;
        }

        var floor = MakeMat("HK_Floor", LoadTex("hk_floor_tiles.png"), new Color(0.75f, 0.85f, 0.8f));
        var wall = MakeMat("HK_Wall", LoadTex("hk_wall.png"), new Color(0.92f, 0.92f, 0.9f));
        var woodL = MakeMat("HK_WoodLight", LoadTex("hk_wood_light.png"), new Color(0.72f, 0.55f, 0.35f));
        var woodD = MakeMat("HK_WoodDark", LoadTex("hk_wood_dark.png"), new Color(0.35f, 0.22f, 0.12f));
        var metal = MakeMat("HK_Metal", LoadTex("hk_locker_metal.png"), new Color(0.55f, 0.58f, 0.55f));
        var fabric = MakeMat("HK_Fabric", LoadTex("hk_seat_fabric.png"), new Color(0.85f, 0.65f, 0.25f));
        var bed = MakeMat("HK_Bedding", LoadTex("hk_bedding.png"), new Color(0.7f, 0.85f, 0.75f));
        AssetDatabase.SaveAssets();

        // Apply onto the model assets' renderers via a temp instance remap stored for next instantiate
        // (Instantiators get materials from the FBX sub-assets; we also fix after instantiate in ImportFaithful)
        _pendingMatMap = new System.Collections.Generic.Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "floor", floor }, { "hk_floor", floor }, { "tile", floor },
            { "wall", wall }, { "hk_wall", wall },
            { "wood_light", woodL }, { "desk", woodL }, { "flap", woodL }, { "chair", woodL }, { "folding", woodL },
            { "wood_dark", woodD }, { "closet", woodD }, { "cabinet", woodD }, { "bed", woodD },
            { "metal", metal }, { "locker", metal },
            { "fabric", fabric }, { "seat", fabric }, { "cushion", fabric },
            { "bedding", bed }, { "mattress", bed }, { "pillow", bed },
        };
    }

    private static System.Collections.Generic.Dictionary<string, Material> _pendingMatMap;

    private static void ApplyTextureMaterials(GameObject root)
    {
        if (_pendingMatMap == null || _pendingMatMap.Count == 0) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string key = (r.sharedMaterial != null ? r.sharedMaterial.name : r.name) + " " + r.gameObject.name;
            key = key.ToLowerInvariant();
            Material chosen = null;
            foreach (var kv in _pendingMatMap)
            {
                if (key.Contains(kv.Key))
                {
                    chosen = kv.Value;
                    break;
                }
            }
            if (chosen != null)
                r.sharedMaterial = chosen;
        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name || root.name.StartsWith(name + "_")) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var f = FindDeep(root.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }
}
#endif

