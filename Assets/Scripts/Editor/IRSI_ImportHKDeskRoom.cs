#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Import Blender HK folding-desk room into Island 2 Interior_PlayerHome and wire FoldableSanctuary.
/// Menu: IRSI / Import HK Desk Room Into Player Home
/// </summary>
public static class IRSI_ImportHKDeskRoom
{
    private const string FbxPath = "Assets/Models/HKDeskRoom/HK_FoldingDesk_Room.fbx";
    private const string InteriorPath = "Assets/Scenes/Interior_PlayerHome.unity";
    private const string InstanceName = "HK_FoldingDesk_Room";
    private const string PrefKey = "IRSI_HKDeskRoom_Imported_v2";

    [InitializeOnLoadMethod]
    private static void AutoImportOnceAfterCompile()
    {
        if (EditorPrefs.GetBool(PrefKey, false)) return;
        if (!File.Exists(FbxPath)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorPrefs.GetBool(PrefKey, false)) return;
            if (!File.Exists(FbxPath)) return;
            try
            {
                ImportIntoPlayerHome();
                EditorPrefs.SetBool(PrefKey, true);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[IRSI] Auto-import HK desk room failed: " + e);
            }
        };
    }

    [MenuItem("IRSI/Import HK Desk Room Into Player Home")]
    public static void ImportIntoPlayerHome()
    {
        if (!File.Exists(FbxPath))
        {
            Debug.LogError("[IRSI] Missing FBX: " + FbxPath);
            return;
        }

        ConfigureModelImporter(FbxPath);
        AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (prefab == null)
        {
            Debug.LogError("[IRSI] Failed to load FBX as GameObject.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(InteriorPath, OpenSceneMode.Single);

        var dressing = GameObject.Find("HomeInteriorDressing");
        if (dressing != null)
            dressing.SetActive(false);

        // Hide blank placeholder floor so Blender room is the visible space
        var floor = GameObject.Find("Floor");
        if (floor != null)
            floor.SetActive(false);

        var old = GameObject.Find(InstanceName);
        if (old != null)
            Object.DestroyImmediate(old);

        var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        room.name = InstanceName;
        room.transform.position = Vector3.zero;
        room.transform.rotation = Quaternion.identity;
        room.transform.localScale = Vector3.one;

        EnsureColliders(room);
        var deskFold = EnsureDeskFold(room);
        var passAudio = EnsureCorridorAudio(room);
        EnsureChairSit(room, deskFold);
        EnsureSpawnInRoom(room);
        AlignMainCameraNearRoom(room);

        WireSanctuary(room, deskFold, passAudio);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = room;
        EditorPrefs.SetBool(PrefKey, true);
        Debug.Log("[IRSI] HK desk room placed in Interior_PlayerHome and wired (sit + fast fold).");
    }

    private static void ConfigureModelImporter(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();
    }

    private static void EnsureColliders(GameObject room)
    {
        string[] solidNames =
        {
            "HK_Floor", "HK_WallBack", "HK_WallLeft", "HK_WallRight_S", "HK_WallRight_N",
            "HK_WallRight_Lintel", "HK_Corridor_Floor", "DeskCabinet", "DeskFlap", "HK_Door",
            "Imp_DeskCabinet", "Imp_DeskFlap", "Imp_DeskPart_1", "Imp_Chair"
        };
        foreach (var t in room.GetComponentsInChildren<Transform>(true))
        {
            bool match = false;
            foreach (var n in solidNames)
            {
                if (t.name == n || t.name.StartsWith(n))
                {
                    match = true;
                    break;
                }
            }
            if (!match) continue;
            if (t.GetComponent<Collider>() != null) continue;
            var mf = t.GetComponent<MeshFilter>();
            // Avoid MeshCollider on huge Tripo meshes (PhysX midphase warning / cost)
            int tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
            if (mf != null && mf.sharedMesh != null && tris > 0 && tris < 200000)
            {
                var mc = t.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
            }
            else
            {
                var box = t.gameObject.AddComponent<BoxCollider>();
                if (t.name.Contains("Chair") || t.name == "Imp_Chair")
                {
                    box.center = new Vector3(0f, 0.45f, 0f);
                    box.size = new Vector3(0.55f, 0.9f, 0.55f);
                    box.isTrigger = true;
                }
                else
                {
                    box.center = new Vector3(0f, 0.5f, 0f);
                    box.size = new Vector3(0.9f, 1.2f, 0.9f);
                }
            }
        }

        var deskHost = FindDeep(room.transform, "Imp_FoldingDesk")
                       ?? FindDeep(room.transform, "DeskRoot")
                       ?? FindDeep(room.transform, "DeskCabinet");
        if (deskHost != null && deskHost.GetComponent<Collider>() == null)
        {
            var box = deskHost.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.8f, 0f);
            box.size = new Vector3(1.4f, 1.6f, 1.4f);
            box.isTrigger = true;
        }
    }

    private static DeskFoldController EnsureDeskFold(GameObject room)
    {
        var hinge = FindDeep(room.transform, "Imp_DeskHinge")
                    ?? FindDeep(room.transform, "DeskHingePivot");
        var deskRoot = FindDeep(room.transform, "Imp_FoldingDesk")
                       ?? FindDeep(room.transform, "DeskRoot");
        var host = deskRoot != null
            ? deskRoot.gameObject
            : (hinge != null && hinge.parent != null ? hinge.parent.gameObject : room);

        var fold = host.GetComponent<DeskFoldController>();
        if (fold == null) fold = host.AddComponent<DeskFoldController>();

        var so = new SerializedObject(fold);
        if (hinge != null)
            so.FindProperty("hinge").objectReferenceValue = hinge;
        if (hinge != null)
        {
            // Open = current local euler at import (frame open pose)
            var e = hinge.localEulerAngles;
            so.FindProperty("openLocalEuler").vector3Value = Vector3.zero;
            // Prefer +90 X closed to match Blender DeskFold on Imp_DeskHinge
            so.FindProperty("closedLocalEuler").vector3Value = new Vector3(90f, 0f, 0f);
        }
        so.FindProperty("startOpen").boolValue = true;
        so.FindProperty("foldSeconds").floatValue = 0.28f;
        so.FindProperty("landShakeSeconds").floatValue = 0.18f;
        so.FindProperty("landShakeDegrees").floatValue = 5f;
        so.FindProperty("interactDistance").floatValue = 3.5f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return fold;
    }

    private static void EnsureChairSit(GameObject room, DeskFoldController deskFold)
    {
        var chair = FindDeep(room.transform, "Imp_Chair");
        if (chair == null)
        {
            Debug.LogWarning("[IRSI] Imp_Chair not found — skip ChairSitController");
            return;
        }

        var sit = chair.GetComponent<ChairSitController>();
        if (sit == null) sit = chair.gameObject.AddComponent<ChairSitController>();

        Transform pose = FindDeep(room.transform, "HK_Cam");
        if (pose == null)
        {
            // Fallback sit camera: slightly above/behind chair looking at desk
            var poseGo = GameObject.Find("DeskSitPose");
            if (poseGo == null) poseGo = new GameObject("DeskSitPose");
            var desk = FindDeep(room.transform, "Imp_FoldingDesk") ?? FindDeep(room.transform, "DeskRoot");
            Vector3 chairPos = chair.position + Vector3.up * 1.15f;
            Vector3 look = desk != null ? desk.position + Vector3.up * 0.85f : chairPos + chair.forward;
            poseGo.transform.position = chairPos - (look - chairPos).normalized * 0.35f + Vector3.up * 0.1f;
            poseGo.transform.LookAt(look);
            pose = poseGo.transform;
        }

        var so = new SerializedObject(sit);
        so.FindProperty("deskFold").objectReferenceValue = deskFold;
        so.FindProperty("sitCameraPose").objectReferenceValue = pose;
        so.FindProperty("interactDistance").floatValue = 2.5f;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (chair.GetComponent<Collider>() == null)
        {
            var box = chair.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(0.55f, 0.9f, 0.55f);
            box.isTrigger = true;
        }
    }

    private static void EnsureSpawnInRoom(GameObject room)
    {
        // Place / create spawn near room center on floor
        Bounds b = default;
        bool has = false;
        foreach (var r in room.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }

        Vector3 pos = has
            ? new Vector3(b.center.x, Mathf.Max(0.05f, b.min.y + 0.05f), b.center.z)
            : new Vector3(0f, 0.1f, 0f);

        // Slightly toward room open side so player sees desk
        pos.z -= 0.4f;

        EnsureNamedSpawn("Spawn_PlayerHome", pos);
        EnsureNamedSpawn("Spawn_IslandReturn", pos);

        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player != null)
        {
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = pos + Vector3.up * 0.9f;
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (cc != null) cc.enabled = true;
        }
    }

    private static void EnsureNamedSpawn(string name, Vector3 pos)
    {
        var go = GameObject.Find(name);
        if (go == null) go = new GameObject(name);
        go.transform.position = pos + Vector3.up * 0.1f;
        go.transform.rotation = Quaternion.identity;
    }

    private static void AlignMainCameraNearRoom(GameObject room)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = GameObject.Find("Main Camera");
            if (camGo != null) cam = camGo.GetComponent<Camera>();
        }
        if (cam == null) return;

        Bounds b = default;
        bool has = false;
        foreach (var r in room.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!has) return;

        // Interior third-person start: behind player looking into room
        var follow = cam.GetComponent<MainIslandCameraFollow>();
        if (follow == null) follow = cam.gameObject.AddComponent<MainIslandCameraFollow>();

        Vector3 look = b.center + new Vector3(0f, 1.2f, 0f);
        cam.transform.position = look + new Vector3(0f, 2.5f, -4.5f);
        cam.transform.LookAt(look);
    }

    private static CorridorFamilyPassAudio EnsureCorridorAudio(GameObject room)
    {
        var door = FindDeep(room.transform, "DoorHinge") ?? FindDeep(room.transform, "HK_Door");
        var host = door != null ? door.gameObject : room;
        var audio = host.GetComponent<CorridorFamilyPassAudio>();
        if (audio == null) audio = host.AddComponent<CorridorFamilyPassAudio>();
        if (host.GetComponent<AudioSource>() == null)
        {
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1f;
            src.minDistance = 1.2f;
            src.maxDistance = 12f;
        }
        return audio;
    }

    private static void WireSanctuary(GameObject room, DeskFoldController deskFold, CorridorFamilyPassAudio passAudio)
    {
        var host = GameObject.Find("FoldableSanctuary");
        if (host == null)
            host = new GameObject("FoldableSanctuary");
        var fs = host.GetComponent<FoldableSanctuary>() ?? host.AddComponent<FoldableSanctuary>();

        var reals = new List<GameObject>();
        AddIfFound(reals, FindDeep(room.transform, "Imp_DeskFlap")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskFlap")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskBook0")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskBook1")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskBook2")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskPlant")?.gameObject);
        AddIfFound(reals, FindDeep(room.transform, "DeskBox")?.gameObject);
        AddIfFound(reals, GameObject.Find("RealProp_Flag"));
        AddIfFound(reals, GameObject.Find("RealProp_Book"));

        var plains = new List<GameObject>();
        AddIfFound(plains, GameObject.Find("PlainWardrobe"));
        AddIfFound(plains, GameObject.Find("PlainDesk"));

        var so = new SerializedObject(fs);
        var realList = so.FindProperty("realProps");
        realList.arraySize = reals.Count;
        for (int i = 0; i < reals.Count; i++)
            realList.GetArrayElementAtIndex(i).objectReferenceValue = reals[i];

        var plainList = so.FindProperty("plainProps");
        plainList.arraySize = plains.Count;
        for (int i = 0; i < plains.Count; i++)
            plainList.GetArrayElementAtIndex(i).objectReferenceValue = plains[i];

        so.FindProperty("deskFold").objectReferenceValue = deskFold;

        var shield = GameObject.Find("ProtectiveShield");
        var warning = GameObject.Find("GazeWarningBanner");
        if (shield != null) so.FindProperty("protectiveShield").objectReferenceValue = shield;
        if (warning != null) so.FindProperty("gazeWarningUi").objectReferenceValue = warning;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (passAudio != null)
        {
            var pso = new SerializedObject(passAudio);
            pso.FindProperty("sanctuary").objectReferenceValue = fs;
            pso.FindProperty("triggerGazeOnPass").boolValue = true;
            pso.ApplyModifiedPropertiesWithoutUndo();
        }

        var demo = Object.FindObjectOfType<SanctuaryGazeDemo>();
        if (demo != null)
        {
            var dso = new SerializedObject(demo);
            dso.FindProperty("sanctuary").objectReferenceValue = fs;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void AddIfFound(List<GameObject> list, GameObject go)
    {
        if (go != null && !list.Contains(go)) list.Add(go);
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
