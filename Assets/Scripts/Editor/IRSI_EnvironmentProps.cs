using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds stylized low-poly environment props and dresses island scenes.
/// Menu: IRSI > Dress Island Environments
/// </summary>
public static class IRSI_EnvironmentProps
{
    private const string PropsDir = "Assets/Art/Props";
    private const string PrefabDir = "Assets/Art/Prefabs";

    [MenuItem("IRSI/Dress Island Environments")]
    public static void DressIslandEnvironments()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        Directory.CreateDirectory(PropsDir);
        Directory.CreateDirectory(PrefabDir);
        BuildAllPropPrefabs();
        DressMainIsland();
        DressExterior("Assets/Scenes/Island1SchoolExterior.unity", IslandTheme.School);
        DressExterior("Assets/Scenes/Island2HomeExterior.unity", IslandTheme.Home);
        DressExterior("Assets/Scenes/Island3CityExterior.unity", IslandTheme.City);
        DressPlayerHomeInterior();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        Debug.Log("[IRSI] Environment props built and islands dressed.");
    }

    private enum IslandTheme { School, Home, City }

    #region Prefab builders

    private static void BuildAllPropPrefabs()
    {
        BuildTree(PropsDir + "/Tree_Park.prefab", new Color(0.35f, 0.55f, 0.3f), 1.1f);
        BuildTree(PropsDir + "/Tree_Street.prefab", new Color(0.3f, 0.5f, 0.35f), 0.85f);
        BuildRoad(PropsDir + "/Road_Straight.prefab", new Vector3(4f, 0.08f, 8f), new Color(0.32f, 0.32f, 0.34f), false);
        BuildRoad(PropsDir + "/Road_Corner.prefab", new Vector3(4f, 0.08f, 4f), new Color(0.32f, 0.32f, 0.34f), true);
        BuildRoad(PropsDir + "/Path_Stone.prefab", new Vector3(2.2f, 0.06f, 3f), new Color(0.55f, 0.52f, 0.48f), false);
        BuildBench(PropsDir + "/Bench.prefab");
        BuildLampPost(PropsDir + "/LampPost.prefab");
        BuildDoorFrame(PropsDir + "/BuildingDoorFrame.prefab");
        BuildPierPlank(PropsDir + "/PierPlank.prefab");
        BuildFoldableDesk(PropsDir + "/FoldableDesk.prefab");
        BuildPlainWardrobe(PropsDir + "/PlainWardrobe.prefab");
        ImproveShoreFlower(PrefabDir + "/ShoreFlower.prefab");
    }

    private static Shader LitShader() =>
        Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");

    private static Material MakeMat(Color c)
    {
        // Persist materials as assets — in-memory materials become null after scene/prefab reload.
        Directory.CreateDirectory(PropsDir + "/Materials");
        string key = ColorUtility.ToHtmlStringRGB(c);
        string path = $"{PropsDir}/Materials/PropMat_{key}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var m = new Material(LitShader()) { color = c };
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (!collider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = MakeMat(color);
        return go;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static void BuildTree(string path, Color foliage, float scale)
    {
        var root = new GameObject("Tree");
        Part(PrimitiveType.Cylinder, "Trunk", root.transform, new Vector3(0f, 0.7f * scale, 0f),
            new Vector3(0.25f, 0.7f, 0.25f) * scale, new Color(0.45f, 0.3f, 0.18f));
        Part(PrimitiveType.Sphere, "FoliageA", root.transform, new Vector3(0f, 1.7f * scale, 0f),
            Vector3.one * 1.4f * scale, foliage, false);
        Part(PrimitiveType.Sphere, "FoliageB", root.transform, new Vector3(0.35f * scale, 1.5f * scale, 0.1f * scale),
            Vector3.one * 1.0f * scale, foliage * 0.9f, false);
        Part(PrimitiveType.Sphere, "FoliageC", root.transform, new Vector3(-0.3f * scale, 1.55f * scale, -0.15f * scale),
            Vector3.one * 0.95f * scale, foliage * 1.05f, false);
        SavePrefab(root, path);
    }

    private static void BuildRoad(string path, Vector3 size, Color color, bool corner)
    {
        var root = new GameObject(corner ? "Road_Corner" : "Road");
        Part(PrimitiveType.Cube, "Surface", root.transform, new Vector3(0f, size.y * 0.5f, 0f), size, color);
        // Center line / edge marks
        Part(PrimitiveType.Cube, "Mark", root.transform, new Vector3(0f, size.y + 0.01f, 0f),
            new Vector3(size.x * 0.08f, 0.02f, size.z * 0.7f), new Color(0.9f, 0.85f, 0.5f), false);
        if (corner)
        {
            Part(PrimitiveType.Cube, "SurfaceB", root.transform, new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f),
                new Vector3(size.z, size.y, size.x), color);
        }
        SavePrefab(root, path);
    }

    private static void BuildBench(string path)
    {
        var root = new GameObject("Bench");
        var wood = new Color(0.55f, 0.38f, 0.25f);
        Part(PrimitiveType.Cube, "Seat", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.12f, 0.5f), wood);
        Part(PrimitiveType.Cube, "Back", root.transform, new Vector3(0f, 0.75f, -0.22f), new Vector3(1.6f, 0.5f, 0.08f), wood);
        Part(PrimitiveType.Cube, "LegL", root.transform, new Vector3(-0.6f, 0.22f, 0f), new Vector3(0.1f, 0.44f, 0.4f), wood * 0.85f);
        Part(PrimitiveType.Cube, "LegR", root.transform, new Vector3(0.6f, 0.22f, 0f), new Vector3(0.1f, 0.44f, 0.4f), wood * 0.85f);
        SavePrefab(root, path);
    }

    private static void BuildLampPost(string path)
    {
        var root = new GameObject("LampPost");
        Part(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.08f, 1.5f, 0.08f),
            new Color(0.25f, 0.25f, 0.28f));
        Part(PrimitiveType.Sphere, "Lamp", root.transform, new Vector3(0f, 3.1f, 0f), new Vector3(0.35f, 0.35f, 0.35f),
            new Color(1f, 0.92f, 0.7f), false);
        var lightGo = new GameObject("PointLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 3.0f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 8f;
        light.intensity = 1.2f;
        light.color = new Color(1f, 0.9f, 0.75f);
        SavePrefab(root, path);
    }

    private static void BuildDoorFrame(string path)
    {
        var root = new GameObject("BuildingDoorFrame");
        var col = new Color(0.4f, 0.28f, 0.2f);
        Part(PrimitiveType.Cube, "Left", root.transform, new Vector3(-0.9f, 1.1f, 0f), new Vector3(0.2f, 2.2f, 0.25f), col);
        Part(PrimitiveType.Cube, "Right", root.transform, new Vector3(0.9f, 1.1f, 0f), new Vector3(0.2f, 2.2f, 0.25f), col);
        Part(PrimitiveType.Cube, "Top", root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(2.0f, 0.2f, 0.25f), col);
        SavePrefab(root, path);
    }

    private static void BuildPierPlank(string path)
    {
        var root = new GameObject("PierPlank");
        var wood = new Color(0.5f, 0.36f, 0.22f);
        for (int i = 0; i < 5; i++)
        {
            Part(PrimitiveType.Cube, "Plank" + i, root.transform,
                new Vector3(0f, 0.08f, -2f + i * 1.05f),
                new Vector3(3.5f, 0.12f, 0.95f), wood * (0.9f + 0.03f * i));
        }
        Part(PrimitiveType.Cube, "PostL", root.transform, new Vector3(-1.5f, -0.4f, 0f), new Vector3(0.2f, 1f, 0.2f), wood * 0.7f);
        Part(PrimitiveType.Cube, "PostR", root.transform, new Vector3(1.5f, -0.4f, 0f), new Vector3(0.2f, 1f, 0.2f), wood * 0.7f);
        SavePrefab(root, path);
    }

    private static void BuildFoldableDesk(string path)
    {
        var root = new GameObject("FoldableDesk");
        var wood = new Color(0.62f, 0.42f, 0.28f);
        var accent = new Color(0.85f, 0.45f, 0.75f);

        Part(PrimitiveType.Cube, "Legs", root.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.8f, 0.7f), wood * 0.75f);
        // Hollow-ish: top surface separate so fold ritual can scale it
        var top = Part(PrimitiveType.Cube, "FoldTop", root.transform, new Vector3(0f, 0.85f, 0f),
            new Vector3(1.5f, 0.08f, 0.8f), wood);
        Part(PrimitiveType.Cube, "RainbowStripe", top.transform, new Vector3(0f, 0.6f, 0f),
            new Vector3(0.9f, 0.15f, 0.9f), accent, false);
        Part(PrimitiveType.Cube, "BookStack", root.transform, new Vector3(0.45f, 0.95f, 0.15f),
            new Vector3(0.25f, 0.12f, 0.2f), new Color(0.55f, 0.35f, 0.8f), false);
        SavePrefab(root, path);
    }

    private static void BuildPlainWardrobe(string path)
    {
        var root = new GameObject("PlainWardrobe");
        var beige = new Color(0.7f, 0.65f, 0.58f);
        Part(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 0.55f), beige);
        Part(PrimitiveType.Cube, "DoorL", root.transform, new Vector3(-0.28f, 1.1f, -0.28f), new Vector3(0.55f, 2.0f, 0.05f), beige * 1.05f, false);
        Part(PrimitiveType.Cube, "DoorR", root.transform, new Vector3(0.28f, 1.1f, -0.28f), new Vector3(0.55f, 2.0f, 0.05f), beige * 0.95f, false);
        Part(PrimitiveType.Sphere, "KnobL", root.transform, new Vector3(-0.05f, 1.1f, -0.32f), Vector3.one * 0.06f, new Color(0.85f, 0.75f, 0.4f), false);
        Part(PrimitiveType.Sphere, "KnobR", root.transform, new Vector3(0.05f, 1.1f, -0.32f), Vector3.one * 0.06f, new Color(0.85f, 0.75f, 0.4f), false);
        SavePrefab(root, path);
    }

    private static void ImproveShoreFlower(string path)
    {
        var root = new GameObject("ShoreFlower");
        Part(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.04f, 0.25f, 0.04f),
            new Color(0.25f, 0.55f, 0.25f), false);
        Part(PrimitiveType.Sphere, "Bloom", root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.35f, 0.2f, 0.35f),
            new Color(0.95f, 0.4f, 0.7f), false);
        Part(PrimitiveType.Sphere, "Center", root.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.12f, 0.08f, 0.12f),
            new Color(1f, 0.85f, 0.35f), false);
        SavePrefab(root, path);
    }

    #endregion

    #region Scene dressing

    private static GameObject SpawnProp(string prefabPath, string instanceName, Vector3 pos, Vector3 euler, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        GameObject go;
        if (prefab != null)
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = instanceName;
        }
        go.name = instanceName;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(euler);
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }

    private static Transform EnsureDressRoot(string scenePath)
    {
        if (!File.Exists(scenePath)) return null;
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var existing = GameObject.Find("EnvironmentDressing");
        if (existing != null) Object.DestroyImmediate(existing);
        var root = new GameObject("EnvironmentDressing");
        return root.transform;
    }

    private static void DressMainIsland()
    {
        var parent = EnsureDressRoot("Assets/Scenes/MainIslandScene.unity");
        if (parent == null) return;

        // Roads toward portals (+X)
        for (int i = 0; i < 3; i++)
            SpawnProp(PropsDir + "/Road_Straight.prefab", "Road_ToPortals_" + i,
                new Vector3(4f + i * 3.5f, 0f, 0f), new Vector3(0f, 90f, 0f), parent);

        SpawnProp(PropsDir + "/Tree_Park.prefab", "Tree_A", new Vector3(6f, 0f, 4f), Vector3.zero, parent);
        SpawnProp(PropsDir + "/Tree_Park.prefab", "Tree_B", new Vector3(6f, 0f, -4f), Vector3.zero, parent);
        SpawnProp(PropsDir + "/Tree_Street.prefab", "Tree_C", new Vector3(10f, 0f, 8f), Vector3.zero, parent);
        SpawnProp(PropsDir + "/LampPost.prefab", "Lamp_Portal", new Vector3(11f, 0f, 2f), Vector3.zero, parent);
        SpawnProp(PropsDir + "/Bench.prefab", "Bench_Hub", new Vector3(3f, 0f, 5f), new Vector3(0f, 180f, 0f), parent);

        NearDoorFrames();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static void NearDoorFrames()
    {
        // Optional: find entrance objects and add frames nearby (always on ground y=0)
        foreach (var t in Object.FindObjectsOfType<Transform>())
        {
            if (t.name.EndsWith("_Entrance") || t.name.StartsWith("Portal_"))
            {
                if (t.name.EndsWith("_Frame")) continue;
                var p = t.position + t.forward * -0.2f;
                p.y = 0f;
                SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", t.name + "_Frame",
                    p, t.rotation.eulerAngles, GameObject.Find("EnvironmentDressing")?.transform);
            }
        }
    }

    private static void DressExterior(string scenePath, IslandTheme theme)
    {
        var parent = EnsureDressRoot(scenePath);
        if (parent == null) return;

        if (theme == IslandTheme.School)
        {
            // Plaza ring of trees
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                SpawnProp(PropsDir + "/Tree_Park.prefab", "PlazaTree_" + i,
                    new Vector3(Mathf.Cos(a) * 12f, 0f, 5f + Mathf.Sin(a) * 12f), Vector3.zero, parent);
            }
            // Path to AffirmationHall (-20,10) and QuietLounge (22,8)
            for (int i = 0; i < 4; i++)
                SpawnProp(PropsDir + "/Path_Stone.prefab", "Path_Hall_" + i,
                    new Vector3(-5f - i * 3f, 0f, 8f + i * 0.5f), new Vector3(0f, 30f, 0f), parent);
            for (int i = 0; i < 4; i++)
                SpawnProp(PropsDir + "/Road_Straight.prefab", "Path_Lounge_" + i,
                    new Vector3(5f + i * 3.5f, 0f, 6f), new Vector3(0f, 90f, 0f), parent);

            SpawnProp(PropsDir + "/Bench.prefab", "Bench_Plaza", new Vector3(2f, 0f, 2f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/LampPost.prefab", "Lamp_Plaza", new Vector3(-2f, 0f, 2f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", "Door_Affirmation",
                new Vector3(-20f, 0f, 10f - 5.5f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", "Door_Lounge",
                new Vector3(22f, 0f, 8f - 4.4f), Vector3.zero, parent);
        }
        else if (theme == IslandTheme.Home)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                SpawnProp(PropsDir + "/Tree_Park.prefab", "ParkTree_" + i,
                    new Vector3(-15f + Mathf.Cos(a) * 6f, 0f, 5f + Mathf.Sin(a) * 6f), Vector3.zero, parent);
            }
            for (int i = 0; i < 5; i++)
                SpawnProp(PropsDir + "/Path_Stone.prefab", "HomePath_" + i,
                    new Vector3(-8f + i * 3f, 0f, 8f + i * 0.8f), new Vector3(0f, 20f, 0f), parent);

            SpawnProp(PropsDir + "/Bench.prefab", "ParkBench", new Vector3(-12f, 0f, 3f), new Vector3(0f, 90f, 0f), parent);
            SpawnProp(PropsDir + "/LampPost.prefab", "HomeLamp", new Vector3(4f, 0f, 10f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", "Door_Home",
                new Vector3(8f, 0f, 12f - 4.4f), Vector3.zero, parent);
        }
        else // City
        {
            for (int i = 0; i < 8; i++)
                SpawnProp(PropsDir + "/Road_Straight.prefab", "MainStreet_" + i,
                    new Vector3(0f, 0f, -28f + i * 7.5f), Vector3.zero, parent);

            for (int i = 0; i < 6; i++)
            {
                SpawnProp(PropsDir + "/Tree_Street.prefab", "StreetTree_L_" + i,
                    new Vector3(-6f, 0f, -20f + i * 8f), Vector3.zero, parent);
                SpawnProp(PropsDir + "/Tree_Street.prefab", "StreetTree_R_" + i,
                    new Vector3(6f, 0f, -20f + i * 8f), Vector3.zero, parent);
                SpawnProp(PropsDir + "/LampPost.prefab", "StreetLamp_" + i,
                    new Vector3(5f, 0f, -18f + i * 8f), Vector3.zero, parent);
            }

            SpawnProp(PropsDir + "/PierPlank.prefab", "Pier", new Vector3(30f, 0.2f, -8f), new Vector3(0f, 90f, 0f), parent);
            SpawnProp(PrefabDir + "/ShoreFlower.prefab", "PierFlower_A", new Vector3(28f, 0f, -6f), Vector3.zero, parent);
            SpawnProp(PrefabDir + "/ShoreFlower.prefab", "PierFlower_B", new Vector3(32f, 0f, -4f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", "Door_Pavilion",
                new Vector3(-25f, 0f, 15f - 4.4f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/BuildingDoorFrame.prefab", "Door_BottlePier",
                new Vector3(30f, 0f, -5f - 4.4f), Vector3.zero, parent);
            SpawnProp(PropsDir + "/Bench.prefab", "SeasideBench", new Vector3(-22f, 0f, 12f), new Vector3(0f, 45f, 0f), parent);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    private static void DressPlayerHomeInterior()
    {
        const string path = "Assets/Scenes/Interior_PlayerHome.unity";
        if (!File.Exists(path)) return;
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        var oldDress = GameObject.Find("HomeInteriorDressing");
        if (oldDress != null) Object.DestroyImmediate(oldDress);
        var dress = new GameObject("HomeInteriorDressing");

        var desk = SpawnProp(PropsDir + "/FoldableDesk.prefab", "FoldableDesk",
            new Vector3(0f, 0f, 1.5f), Vector3.zero, dress.transform);
        var wardrobe = SpawnProp(PropsDir + "/PlainWardrobe.prefab", "PlainWardrobe",
            new Vector3(2.2f, 0f, 2f), new Vector3(0f, -30f, 0f), dress.transform);
        wardrobe.SetActive(false);

        // Keep / find rainbow props
        var realFlag = GameObject.Find("RealProp_Flag");
        var realBook = GameObject.Find("RealProp_Book");
        var shield = GameObject.Find("ProtectiveShield");
        var warning = GameObject.Find("GazeWarningBanner");

        var host = GameObject.Find("FoldableSanctuary");
        FoldableSanctuary fs = null;
        if (host != null) fs = host.GetComponent<FoldableSanctuary>();
        if (fs == null)
        {
            if (host == null) host = new GameObject("FoldableSanctuary");
            fs = host.GetComponent<FoldableSanctuary>() ?? host.AddComponent<FoldableSanctuary>();
        }

        var so = new SerializedObject(fs);
        var realList = so.FindProperty("realProps");
        var reals = new List<GameObject>();
        if (desk != null) reals.Add(desk);
        if (realFlag != null) reals.Add(realFlag);
        if (realBook != null) reals.Add(realBook);
        // Also fold the desk top specifically if present
        var foldTop = desk != null ? desk.transform.Find("FoldTop") : null;
        if (foldTop != null) reals.Add(foldTop.gameObject);

        realList.arraySize = reals.Count;
        for (int i = 0; i < reals.Count; i++)
            realList.GetArrayElementAtIndex(i).objectReferenceValue = reals[i];

        var plainList = so.FindProperty("plainProps");
        plainList.arraySize = 1;
        plainList.GetArrayElementAtIndex(0).objectReferenceValue = wardrobe;

        if (shield != null) so.FindProperty("protectiveShield").objectReferenceValue = shield;
        if (warning != null) so.FindProperty("gazeWarningUi").objectReferenceValue = warning;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[IRSI] PlayerHome wired FoldableDesk + PlainWardrobe to FoldableSanctuary.");
    }

    #endregion
}
