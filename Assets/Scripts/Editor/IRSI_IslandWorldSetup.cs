using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds large exterior islands, interiors, player prefab, Aura HUD, and hub portals.
/// Menu: IRSI > Build Island World
/// </summary>
public static class IRSI_IslandWorldSetup
{
    private const string PlayerPrefabPath = "Assets/Art/Prefabs/Player.prefab";
    private const string CharacterFbxPath =
        "Assets/Art/Characters/Meshy_AI_tripo_convert_18b8827_biped/Meshy_AI_tripo_convert_18b8827_biped_Character_output.fbx";

    [MenuItem("IRSI/Build Island World")]
    public static void BuildIslandWorld()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        EnsureFolders();
        CreatePropPrefabs();
        CreatePlayerPrefab();
        BuildExteriorIsland(SceneNames.Island1SchoolExterior, IslandTheme.School);
        BuildExteriorIsland(SceneNames.Island2HomeExterior, IslandTheme.Home);
        BuildExteriorIsland(SceneNames.Island3CityExterior, IslandTheme.City);
        BuildInterior(SceneNames.InteriorAffirmationHall, InteriorKind.AffirmationHall);
        BuildInterior(SceneNames.InteriorQuietLounge, InteriorKind.QuietLounge);
        BuildInterior(SceneNames.InteriorPlayerHome, InteriorKind.PlayerHome);
        BuildInterior(SceneNames.InteriorSafePavilion, InteriorKind.SafePavilion);
        BuildInterior(SceneNames.InteriorBottlePier, InteriorKind.BottlePier);
        UpgradeMainIslandHub();
        AddAllScenesToBuildSettings();
        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("[IRSI] Island world build complete. Run IRSI > Dress Island Environments for trees/roads/props.");
    }

    [MenuItem("IRSI/Snap Buildings To Ground")]
    public static void SnapBuildingsToGroundMenu()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("Stop Play mode first.");
            return;
        }

        var scenes = new[]
        {
            "Assets/Scenes/MainIslandScene.unity",
            "Assets/Scenes/Island1SchoolExterior.unity",
            "Assets/Scenes/Island2HomeExterior.unity",
            "Assets/Scenes/Island3CityExterior.unity",
        };

        int snapped = 0;
        foreach (var path in scenes)
        {
            if (!File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            snapped += SnapBuildingsInActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        Debug.Log($"[IRSI] Snapped {snapped} buildings/portals/frames to ground.");
    }

    private static int SnapBuildingsInActiveScene()
    {
        int count = 0;
        foreach (var go in Object.FindObjectsOfType<GameObject>())
        {
            if (go == null) continue;
            // Root objects, or direct EnvironmentDressing children (door frames)
            var parent = go.transform.parent;
            if (parent != null && parent.name != "EnvironmentDressing")
                continue;

            if (!IsGroundableStructure(go.name)) continue;
            if (SnapObjectBottomToGround(go, 0f))
                count++;
        }

        // Spawns: keep slightly above ground for CharacterController
        foreach (var go in Object.FindObjectsOfType<GameObject>())
        {
            if (go == null || !go.name.StartsWith("Spawn_")) continue;
            var p = go.transform.position;
            if (Mathf.Abs(p.y - 0.1f) > 0.001f)
            {
                p.y = 0.1f;
                go.transform.position = p;
                count++;
            }
        }

        return count;
    }

    private static bool IsGroundableStructure(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (name == "IslandGround" || name == "MainIsland" || name == "Player" || name == "Floor")
            return false;
        if (name == "Main Camera" || name == "Directional Light" || name == "Canvas" ||
            name == "EventSystem" || name == "AuraManager" || name == "EnvironmentDressing")
            return false;

        if (name.StartsWith("Portal_") || name.StartsWith("Ferry") || name.StartsWith("Door_"))
            return true;
        if (name.EndsWith("_Frame") || name.EndsWith("_Entrance"))
            return true;
        if (name == "AffirmationHall" || name == "QuietLounge" || name == "PlayerHome" ||
            name == "NeighborHouse" || name == "SafePavilion" || name == "BottlePier" ||
            name == "Bridge" || name == "BulletinBoard" || name == "ActivityEntrance" ||
            name == "SchoolPlaza" || name == "TrackField" || name == "Park" || name == "MainStreet")
            return true;
        return false;
    }

    private static bool SnapObjectBottomToGround(GameObject go, float groundY)
    {
        float bottom;
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers != null && renderers.Length > 0)
        {
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            bottom = b.min.y;
        }
        else
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
                bottom = col.bounds.min.y;
            else
                bottom = go.transform.position.y - go.transform.lossyScale.y * 0.5f;
        }

        float dy = groundY - bottom;
        if (Mathf.Abs(dy) < 0.001f) return false;
        go.transform.position += Vector3.up * dy;
        return true;
    }

    [MenuItem("IRSI/Create Player Prefab Only")]
    public static void CreatePlayerPrefabMenu()
    {
        EnsureFolders();
        CreatePlayerPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("[IRSI] Player prefab created at " + PlayerPrefabPath);
    }

    private enum IslandTheme { School, Home, City }
    private enum InteriorKind { AffirmationHall, QuietLounge, PlayerHome, SafePavilion, BottlePier }

    private static void EnsureFolders()
    {
        Directory.CreateDirectory("Assets/Art/Prefabs");
        Directory.CreateDirectory("Assets/Art/Props");
        Directory.CreateDirectory("Assets/UI/Prefabs");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Resources/Characters");
        AssetDatabase.Refresh();
    }

    private static void CreatePropPrefabs()
    {
        CreateColoredCubePrefab("Assets/Art/Prefabs/QueerBusSign.prefab", new Vector3(0.8f, 0.5f, 0.05f),
            new Color(1f, 0.55f, 0.75f), "QueerBusSign");
        CreateColoredCubePrefab("Assets/Art/Prefabs/MessageBottle.prefab", new Vector3(0.25f, 0.55f, 0.25f),
            new Color(0.55f, 0.8f, 0.95f), "MessageBottle");
        CreateColoredCubePrefab("Assets/Art/Prefabs/ShoreFlower.prefab", new Vector3(0.35f, 0.2f, 0.35f),
            new Color(0.95f, 0.4f, 0.7f), "ShoreFlower");
        CreateColoredCubePrefab("Assets/Art/Prefabs/SanctuaryRainbowProp.prefab", new Vector3(0.4f, 0.6f, 0.1f),
            new Color(0.9f, 0.5f, 1f), "SanctuaryRainbowProp");
        CreateColoredCubePrefab("Assets/Art/Prefabs/PlainFurniture.prefab", new Vector3(1.2f, 0.8f, 0.6f),
            new Color(0.65f, 0.6f, 0.55f), "PlainFurniture");
        CreateShieldPrefab("Assets/Art/Prefabs/ProtectiveShield.prefab");
    }

    private static void CreateColoredCubePrefab(string path, Vector3 scale, Color color, string name)
    {
        if (File.Exists(path)) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            r.sharedMaterial.color = color;
        }
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static void CreateShieldPrefab(string path)
    {
        if (File.Exists(path)) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "ProtectiveShield";
        go.transform.localScale = new Vector3(4f, 2.5f, 4f);
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            var c = new Color(0.5f, 0.9f, 1f, 0.25f);
            r.sharedMaterial.color = c;
        }
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static void CreatePlayerPrefab()
    {
        // Orientation + walk animator are owned by IRSI_SetupNewPlayer.
        IRSI_SetupNewPlayer.RebuildPlayerPrefabOnly();
    }

    private static Bounds CalculateBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        // Convert to local-ish size using lossy scale approx
        return new Bounds(b.center - go.transform.position, b.size);
    }

    private static GameObject SpawnPlayer(Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player;
        if (prefab != null)
            player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        else
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerMovement>();
        }
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = pos;
        return player;
    }

    private static void EnsureAuraAndVolume()
    {
        if (Object.FindObjectOfType<AuraManager>() == null)
        {
            var am = new GameObject("AuraManager");
            am.AddComponent<AuraManager>();
        }
    }

    private static void BuildAuraHud(Transform canvas)
    {
        if (canvas.Find("AuraHUD") != null) return;
        var hud = new GameObject("AuraHUD");
        hud.transform.SetParent(canvas, false);
        var hudRect = hud.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(0f, 1f);
        hudRect.pivot = new Vector2(0f, 1f);
        hudRect.anchoredPosition = new Vector2(20f, -20f);
        hudRect.sizeDelta = new Vector2(280f, 70f);
        var ctrl = hud.AddComponent<AuraHUDController>();

        var sliderGo = new GameObject("AuraSlider");
        sliderGo.transform.SetParent(hud.transform, false);
        var sRect = sliderGo.AddComponent<RectTransform>();
        sRect.anchorMin = Vector2.zero;
        sRect.anchorMax = Vector2.one;
        sRect.offsetMin = new Vector2(0, 28);
        sRect.offsetMax = Vector2.zero;
        var slider = sliderGo.AddComponent<Slider>();
        var bg = new GameObject("Background");
        bg.transform.SetParent(sliderGo.transform, false);
        var bgR = bg.AddComponent<RectTransform>();
        bgR.anchorMin = Vector2.zero; bgR.anchorMax = Vector2.one;
        bgR.offsetMin = bgR.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f, 0.9f);
        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faR = fillArea.AddComponent<RectTransform>();
        faR.anchorMin = Vector2.zero; faR.anchorMax = Vector2.one;
        faR.offsetMin = new Vector2(4, 4); faR.offsetMax = new Vector2(-4, -4);
        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        var fR = fill.AddComponent<RectTransform>();
        fR.anchorMin = Vector2.zero; fR.anchorMax = Vector2.one;
        fR.offsetMin = fR.offsetMax = Vector2.zero;
        var fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.45f, 0.85f, 1f);
        slider.fillRect = fR;
        slider.targetGraphic = fillImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0; slider.maxValue = 100; slider.value = 100;

        var labelGo = new GameObject("AuraLabel");
        labelGo.transform.SetParent(hud.transform, false);
        var lR = labelGo.AddComponent<RectTransform>();
        lR.anchorMin = new Vector2(0, 0); lR.anchorMax = new Vector2(1, 0);
        lR.pivot = new Vector2(0.5f, 0f);
        lR.sizeDelta = new Vector2(0, 24);
        lR.anchoredPosition = Vector2.zero;
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        AssignFont(tmp);
        tmp.text = "Aura 100";
        tmp.fontSize = 16;

        var prompt = new GameObject("DeepBreathPrompt");
        prompt.transform.SetParent(canvas, false);
        var pR = prompt.AddComponent<RectTransform>();
        pR.anchorMin = new Vector2(0.5f, 0.15f);
        pR.anchorMax = new Vector2(0.5f, 0.15f);
        pR.sizeDelta = new Vector2(420, 40);
        var pTmp = prompt.AddComponent<TextMeshProUGUI>();
        AssignFont(pTmp);
        pTmp.text = "Hold Space — Deep Breath";
        pTmp.alignment = TextAlignmentOptions.Center;
        pTmp.fontSize = 22;
        prompt.SetActive(false);

        var ring = new GameObject("BreathRing");
        ring.transform.SetParent(canvas, false);
        var ringR = ring.AddComponent<RectTransform>();
        ringR.anchorMin = ringR.anchorMax = new Vector2(0.5f, 0.5f);
        ringR.sizeDelta = new Vector2(180, 180);
        var ringImg = ring.AddComponent<Image>();
        ringImg.color = new Color(0.6f, 0.9f, 1f, 0.35f);
        var cg = ring.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        ring.AddComponent<BreathRingUI>();

        var so = new SerializedObject(ctrl);
        so.FindProperty("auraSlider").objectReferenceValue = slider;
        so.FindProperty("auraLabel").objectReferenceValue = tmp;
        so.FindProperty("deepBreathPrompt").objectReferenceValue = prompt;
        so.ApplyModifiedProperties();
    }

    private static void AssignFont(TMP_Text t)
    {
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) t.font = font;
    }

    private static GameObject EnsureCanvas()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas != null) return canvas;
        canvas = new GameObject("Canvas");
        var c = canvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvas.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static void EnsureCameraLight()
    {
        if (Camera.main == null)
        {
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0, 18, -22);
            cam.transform.rotation = Quaternion.Euler(40, 0, 0);
        }
        if (Object.FindObjectOfType<Light>() == null)
        {
            var light = new GameObject("Directional Light");
            var l = light.AddComponent<Light>();
            l.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        if (GameObject.Find("EventSystem") == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
    }

    private static void BuildExteriorIsland(string sceneName, IslandTheme theme)
    {
        var path = $"Assets/Scenes/{sceneName}.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsureCameraLight();
        EnsureAuraAndVolume();

        // Ground ~50x50 (plane scale 5 = 50 units) — matches player visual scale better
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "IslandGround";
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        var gMat = ground.GetComponent<Renderer>();
        if (gMat != null)
        {
            gMat.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            gMat.sharedMaterial.color = theme == IslandTheme.City
                ? new Color(0.35f, 0.35f, 0.38f)
                : theme == IslandTheme.Home
                    ? new Color(0.45f, 0.55f, 0.4f)
                    : new Color(0.5f, 0.62f, 0.45f);
        }

        SpawnPlayer(new Vector3(0f, 0.1f, -20f));
        var spawnHub = new GameObject("Spawn_HubArrival");
        spawnHub.transform.position = new Vector3(0f, 0.1f, -20f);

        // Return ferry to main island
        CreatePortal("FerryToMainIsland", new Vector3(0f, 1f, -40f), new Vector3(4f, 2f, 2f),
            SceneNames.MainIsland, "IslandReturn", typeof(IslandTravelTrigger));

        var canvas = EnsureCanvas();
        BuildAuraHud(canvas.transform);

        if (theme == IslandTheme.School)
        {
            PlaceBuilding("AffirmationHall", new Vector3(-20f, 2f, 10f), new Vector3(12f, 4f, 10f),
                new Color(0.75f, 0.7f, 0.85f), SceneNames.InteriorAffirmationHall, "AffirmationHall");
            PlaceBuilding("QuietLounge", new Vector3(22f, 1.5f, 8f), new Vector3(10f, 3f, 8f),
                new Color(0.7f, 0.85f, 0.9f), SceneNames.InteriorQuietLounge, "QuietLounge");
            PlaceLandmark("SchoolPlaza", new Vector3(0f, 0.05f, 5f), new Vector3(16f, 0.1f, 16f),
                new Color(0.6f, 0.6f, 0.55f));
            PlaceLandmark("TrackField", new Vector3(0f, 0.05f, 30f), new Vector3(30f, 0.1f, 18f),
                new Color(0.4f, 0.55f, 0.35f));
        }
        else if (theme == IslandTheme.Home)
        {
            PlaceBuilding("PlayerHome", new Vector3(8f, 2f, 12f), new Vector3(10f, 4f, 8f),
                new Color(0.85f, 0.75f, 0.65f), SceneNames.InteriorPlayerHome, "PlayerHome");
            PlaceLandmark("Park", new Vector3(-15f, 0.05f, 5f), new Vector3(14f, 0.1f, 14f),
                new Color(0.4f, 0.65f, 0.4f));
            PlaceLandmark("NeighborHouse", new Vector3(-25f, 2f, 18f), new Vector3(8f, 4f, 7f),
                new Color(0.7f, 0.7f, 0.75f));
        }
        else // City
        {
            PlaceBuilding("SafePavilion", new Vector3(-25f, 1.5f, 15f), new Vector3(10f, 3f, 8f),
                new Color(0.55f, 0.8f, 0.7f), SceneNames.InteriorSafePavilion, "SafePavilion");
            PlaceBuilding("BottlePier", new Vector3(30f, 1.2f, -5f), new Vector3(12f, 2.5f, 8f),
                new Color(0.5f, 0.65f, 0.85f), SceneNames.InteriorBottlePier, "BottlePier");
            PlaceLandmark("MainStreet", new Vector3(0f, 0.05f, 0f), new Vector3(8f, 0.1f, 70f),
                new Color(0.3f, 0.3f, 0.32f));
            PlaceLandmark("Bridge", new Vector3(0f, 0f, 20f), new Vector3(10f, 0.5f, 4f),
                new Color(0.45f, 0.45f, 0.5f));

            var stress = PlaceTriggerVolume("GazeStressZone", new Vector3(0f, 1f, 5f), new Vector3(10f, 3f, 40f));
            var gz = stress.AddComponent<GazeZone>();
            var so = new SerializedObject(gz);
            so.FindProperty("kind").enumValueIndex = (int)GazeZoneKind.Stress;
            so.FindProperty("depletePerSecond").floatValue = 5f;
            so.ApplyModifiedProperties();
        }

        EditorSceneManager.SaveScene(scene, path);
    }

    private static void PlaceBuilding(string name, Vector3 pos, Vector3 scale, Color color,
        string interiorScene, string entranceId)
    {
        // Cube pivot is center — sit bottom on ground (y=0)
        pos.y = scale.y * 0.5f;

        var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = name;
        building.transform.position = pos;
        building.transform.localScale = scale;
        var r = building.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            r.sharedMaterial.color = color;
        }

        // Door trigger at front, also grounded
        float doorH = 2.2f;
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = name + "_Entrance";
        door.transform.position = new Vector3(pos.x, doorH * 0.5f, pos.z - scale.z * 0.55f);
        door.transform.localScale = new Vector3(2.2f, doorH, 1.2f);
        Object.DestroyImmediate(door.GetComponent<MeshRenderer>());
        var col = door.GetComponent<Collider>();
        col.isTrigger = true;
        var entrance = door.AddComponent<BuildingEntranceTrigger>();
        var so = new SerializedObject(entrance);
        so.FindProperty("interiorScene").stringValue = interiorScene;
        so.FindProperty("entranceId").stringValue = entranceId;
        so.ApplyModifiedProperties();

        var spawn = new GameObject("Spawn_" + entranceId);
        spawn.transform.position = new Vector3(door.transform.position.x, 0.1f, door.transform.position.z - 2f);
    }

    private static void PlaceLandmark(string name, Vector3 pos, Vector3 scale, Color color)
    {
        // Cube pivot is center — sit bottom on ground (y=0)
        pos.y = scale.y * 0.5f;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            r.sharedMaterial.color = color;
        }
    }

    private static GameObject PlaceTriggerVolume(string name, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
        go.GetComponent<Collider>().isTrigger = true;
        return go;
    }

    private static void CreatePortal(string name, Vector3 pos, Vector3 scale, string targetScene, string spawnId, System.Type triggerType)
    {
        // Remove stale portal / frame if rebuilding
        var existing = GameObject.Find(name);
        if (existing != null) Object.DestroyImmediate(existing);
        var existingFrame = GameObject.Find(name + "_Frame");
        if (existingFrame != null) Object.DestroyImmediate(existingFrame);

        pos.y = scale.y * 0.5f;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Collider>().isTrigger = true;
        var r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            r.sharedMaterial.color = new Color(0.3f, 0.5f, 0.9f, 0.7f);
        }
        var trigger = go.AddComponent(triggerType);
        var so = new SerializedObject(trigger);
        var ts = so.FindProperty("targetScene");
        if (ts != null) ts.stringValue = targetScene;
        var sid = so.FindProperty("spawnId");
        if (sid != null) sid.stringValue = spawnId;
        so.ApplyModifiedProperties();
    }

    private static void BuildInterior(string sceneName, InteriorKind kind)
    {
        var path = $"Assets/Scenes/{sceneName}.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsureCameraLight();
        EnsureAuraAndVolume();

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);

        SpawnPlayer(new Vector3(0f, 0.1f, -4f));

        var exit = GameObject.CreatePrimitive(PrimitiveType.Cube);
        exit.name = "ExitDoor";
        exit.transform.position = new Vector3(0f, 1f, -8f);
        exit.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
        exit.GetComponent<Collider>().isTrigger = true;
        exit.AddComponent<BuildingExitTrigger>();
        var er = exit.GetComponent<Renderer>();
        if (er != null)
        {
            er.sharedMaterial = new Material(Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit"));
            er.sharedMaterial.color = new Color(0.9f, 0.6f, 0.3f);
        }

        var canvas = EnsureCanvas();
        BuildAuraHud(canvas.transform);

        switch (kind)
        {
            case InteriorKind.AffirmationHall:
                SetupAffirmationHall();
                break;
            case InteriorKind.QuietLounge:
                SetupQuietLounge();
                break;
            case InteriorKind.PlayerHome:
                SetupPlayerHome();
                break;
            case InteriorKind.SafePavilion:
                SetupSafePavilion(canvas.transform);
                break;
            case InteriorKind.BottlePier:
                SetupBottlePier(canvas.transform);
                break;
        }

        EditorSceneManager.SaveScene(scene, path);
    }

    private static void SetupAffirmationHall()
    {
        var npc = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npc.name = "ResonancePartner";
        npc.transform.position = new Vector3(0f, 1f, 3f);
        var lightGo = new GameObject("PartnerLight");
        lightGo.transform.SetParent(npc.transform, false);
        lightGo.transform.localPosition = Vector3.up * 1.2f;
        var pl = lightGo.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.range = 5f;
        pl.color = new Color(1f, 0.75f, 0.35f);

        var zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        zone.name = "ResonanceZone";
        zone.transform.position = new Vector3(0f, 1f, 2f);
        zone.transform.localScale = new Vector3(6f, 3f, 6f);
        Object.DestroyImmediate(zone.GetComponent<MeshRenderer>());
        zone.GetComponent<Collider>().isTrigger = true;
        var rz = zone.AddComponent<ResonanceZone>();
        var bus = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/QueerBusSign.prefab");
        var toast = new GameObject("QueerBusSignToast");
        toast.transform.SetParent(EnsureCanvas().transform, false);
        var tr = toast.AddComponent<RectTransform>();
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.7f);
        tr.sizeDelta = new Vector2(460, 80);
        var tmp = toast.AddComponent<TextMeshProUGUI>();
        AssignFont(tmp);
        tmp.text = "Unlocked: Queer Bus Sign (香港酷兒小巴牌)";
        tmp.alignment = TextAlignmentOptions.Center;
        toast.SetActive(false);

        var so = new SerializedObject(rz);
        so.FindProperty("partnerLight").objectReferenceValue = pl;
        so.FindProperty("queerBusSignPrefab").objectReferenceValue = bus;
        so.FindProperty("busSignToastUi").objectReferenceValue = toast;
        so.ApplyModifiedProperties();
    }

    private static void SetupQuietLounge()
    {
        var safe = PlaceTriggerVolume("LoungeSafeZone", new Vector3(0f, 1f, 0f), new Vector3(10f, 3f, 10f));
        var gz = safe.AddComponent<GazeZone>();
        var so = new SerializedObject(gz);
        so.FindProperty("kind").enumValueIndex = (int)GazeZoneKind.Safe;
        so.ApplyModifiedProperties();
    }

    private static void SetupPlayerHome()
    {
        var real = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/SanctuaryRainbowProp.prefab");
        var plain = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/PlainFurniture.prefab");
        var shieldPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/ProtectiveShield.prefab");

        var realA = real != null ? (GameObject)PrefabUtility.InstantiatePrefab(real) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        realA.name = "RealProp_Flag";
        realA.transform.position = new Vector3(-1.5f, 0.8f, 1f);
        var realB = real != null ? (GameObject)PrefabUtility.InstantiatePrefab(real) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        realB.name = "RealProp_Book";
        realB.transform.position = new Vector3(1.2f, 0.6f, 1.5f);

        var plainA = plain != null ? (GameObject)PrefabUtility.InstantiatePrefab(plain) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        plainA.name = "PlainDesk";
        plainA.transform.position = new Vector3(0f, 0.4f, 2f);
        plainA.SetActive(false);

        var shield = shieldPf != null ? (GameObject)PrefabUtility.InstantiatePrefab(shieldPf) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shield.name = "ProtectiveShield";
        shield.transform.position = new Vector3(0f, 1f, 1f);
        shield.SetActive(false);

        var warning = new GameObject("GazeWarningBanner");
        warning.transform.SetParent(EnsureCanvas().transform, false);
        var wr = warning.AddComponent<RectTransform>();
        wr.anchorMin = wr.anchorMax = new Vector2(0.5f, 0.85f);
        wr.sizeDelta = new Vector2(500, 50);
        var wt = warning.AddComponent<TextMeshProUGUI>();
        AssignFont(wt);
        wt.text = "Outside gaze — Press F to fold (3s)";
        wt.alignment = TextAlignmentOptions.Center;
        warning.SetActive(false);

        var host = new GameObject("FoldableSanctuary");
        var fs = host.AddComponent<FoldableSanctuary>();
        var so = new SerializedObject(fs);
        var realList = so.FindProperty("realProps");
        realList.arraySize = 2;
        realList.GetArrayElementAtIndex(0).objectReferenceValue = realA;
        realList.GetArrayElementAtIndex(1).objectReferenceValue = realB;
        var plainList = so.FindProperty("plainProps");
        plainList.arraySize = 1;
        plainList.GetArrayElementAtIndex(0).objectReferenceValue = plainA;
        so.FindProperty("protectiveShield").objectReferenceValue = shield;
        so.FindProperty("gazeWarningUi").objectReferenceValue = warning;
        so.ApplyModifiedProperties();

        var gaze = PlaceTriggerVolume("ExternalGazeDemo", new Vector3(3f, 1f, -2f), new Vector3(2f, 2f, 2f));
        var demo = gaze.AddComponent<SanctuaryGazeDemo>();
        var demoSo = new SerializedObject(demo);
        demoSo.FindProperty("sanctuary").objectReferenceValue = fs;
        demoSo.ApplyModifiedProperties();
    }

    private static void SetupSafePavilion(Transform canvas)
    {
        var safe = PlaceTriggerVolume("PavilionSafeZone", new Vector3(0f, 1f, 0f), new Vector3(12f, 3f, 12f));
        var gz = safe.AddComponent<GazeZone>();
        var prompt = canvas.Find("DeepBreathPrompt");
        var so = new SerializedObject(gz);
        so.FindProperty("kind").enumValueIndex = (int)GazeZoneKind.Safe;
        if (prompt != null) so.FindProperty("deepBreathPromptUi").objectReferenceValue = prompt.gameObject;
        so.ApplyModifiedProperties();
    }

    private static void SetupBottlePier(Transform canvas)
    {
        var host = new GameObject("AsynchronousEchoes");
        var echoes = host.AddComponent<AsynchronousEchoes>();
        var bottlePf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/MessageBottle.prefab");
        var flowerPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/ShoreFlower.prefab");
        var water = new GameObject("WaterSpawn");
        water.transform.position = new Vector3(0f, 0.2f, 4f);
        var flowerSpawn = new GameObject("FlowerSpawn");
        flowerSpawn.transform.position = new Vector3(2f, 0.1f, 3f);

        // Compose UI
        var panel = new GameObject("BottleCompose");
        panel.transform.SetParent(canvas, false);
        var pr = panel.AddComponent<RectTransform>();
        pr.anchorMin = new Vector2(0.5f, 0f);
        pr.anchorMax = new Vector2(0.5f, 0f);
        pr.pivot = new Vector2(0.5f, 0f);
        pr.anchoredPosition = new Vector2(0, 30);
        pr.sizeDelta = new Vector2(520, 100);
        panel.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.18f, 0.92f);

        var inputGo = new GameObject("Input");
        inputGo.transform.SetParent(panel.transform, false);
        var ir = inputGo.AddComponent<RectTransform>();
        ir.anchorMin = new Vector2(0.05f, 0.45f);
        ir.anchorMax = new Vector2(0.7f, 0.9f);
        ir.offsetMin = ir.offsetMax = Vector2.zero;
        inputGo.AddComponent<Image>().color = Color.white;
        var input = inputGo.AddComponent<TMP_InputField>();
        var textArea = new GameObject("Text");
        textArea.transform.SetParent(inputGo.transform, false);
        var tar = textArea.AddComponent<RectTransform>();
        tar.anchorMin = Vector2.zero; tar.anchorMax = Vector2.one;
        tar.offsetMin = new Vector2(8, 4); tar.offsetMax = new Vector2(-8, -4);
        var tc = textArea.AddComponent<TextMeshProUGUI>();
        AssignFont(tc); tc.color = Color.black; tc.fontSize = 16;
        input.textViewport = tar; input.textComponent = tc;

        var sendGo = new GameObject("SendButton");
        sendGo.transform.SetParent(panel.transform, false);
        var sr = sendGo.AddComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.72f, 0.45f);
        sr.anchorMax = new Vector2(0.95f, 0.9f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;
        sendGo.AddComponent<Image>().color = new Color(0.25f, 0.5f, 0.9f);
        var sendBtn = sendGo.AddComponent<Button>();
        var st = new GameObject("Text");
        st.transform.SetParent(sendGo.transform, false);
        var str = st.AddComponent<RectTransform>();
        str.anchorMin = Vector2.zero; str.anchorMax = Vector2.one;
        str.offsetMin = str.offsetMax = Vector2.zero;
        var stt = st.AddComponent<TextMeshProUGUI>();
        AssignFont(stt); stt.text = "Send"; stt.alignment = TextAlignmentOptions.Center;

        // Message popup
        var popup = new GameObject("BottleMessagePopup");
        popup.transform.SetParent(canvas, false);
        var popR = popup.AddComponent<RectTransform>();
        popR.anchorMin = popR.anchorMax = new Vector2(0.5f, 0.5f);
        popR.sizeDelta = new Vector2(480, 260);
        popup.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f, 0.96f);
        var msg = new GameObject("Message");
        msg.transform.SetParent(popup.transform, false);
        var mr = msg.AddComponent<RectTransform>();
        mr.anchorMin = new Vector2(0.08f, 0.45f); mr.anchorMax = new Vector2(0.92f, 0.9f);
        mr.offsetMin = mr.offsetMax = Vector2.zero;
        var msgT = msg.AddComponent<TextMeshProUGUI>();
        AssignFont(msgT); msgT.fontSize = 20;
        popup.SetActive(false);

        Button MakeBtn(string n, string label, Vector2 anchorMin, Vector2 anchorMax)
        {
            var b = new GameObject(n);
            b.transform.SetParent(popup.transform, false);
            var br = b.AddComponent<RectTransform>();
            br.anchorMin = anchorMin; br.anchorMax = anchorMax;
            br.offsetMin = new Vector2(6, 6); br.offsetMax = new Vector2(-6, -6);
            b.AddComponent<Image>().color = new Color(0.3f, 0.45f, 0.7f);
            var btn = b.AddComponent<Button>();
            var tgo = new GameObject("Text");
            tgo.transform.SetParent(b.transform, false);
            var tr = tgo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            var tt = tgo.AddComponent<TextMeshProUGUI>();
            AssignFont(tt); tt.text = label; tt.fontSize = 14; tt.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        var lampBtn = MakeBtn("LampBtn", "Light Up Warm Lamp", new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.35f));
        var flowerBtn = MakeBtn("FlowerBtn", "Plant a Flower", new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.35f));

        var so = new SerializedObject(echoes);
        so.FindProperty("bottlePrefab").objectReferenceValue = bottlePf;
        so.FindProperty("flowerPrefab").objectReferenceValue = flowerPf;
        so.FindProperty("waterSpawn").objectReferenceValue = water.transform;
        so.FindProperty("flowerSpawn").objectReferenceValue = flowerSpawn.transform;
        so.FindProperty("composeInput").objectReferenceValue = input;
        so.FindProperty("sendButton").objectReferenceValue = sendBtn;
        so.FindProperty("messagePopup").objectReferenceValue = popup;
        so.FindProperty("messageLabel").objectReferenceValue = msgT;
        so.FindProperty("lampButton").objectReferenceValue = lampBtn;
        so.FindProperty("flowerButton").objectReferenceValue = flowerBtn;
        so.ApplyModifiedProperties();
    }

    private static void UpgradeMainIslandHub()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        // Remove old road if present
        var oldRoad = GameObject.Find("RoadToOtherIslands");
        if (oldRoad != null) Object.DestroyImmediate(oldRoad);

        // Replace player with prefab
        var oldPlayer = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        Vector3 ppos = oldPlayer != null ? oldPlayer.transform.position : new Vector3(0f, 0.1f, 0f);
        if (oldPlayer != null) Object.DestroyImmediate(oldPlayer);
        SpawnPlayer(ppos);

        // Main island ground (~40x40 at plane scale 4)
        var ground = GameObject.Find("MainIsland");
        if (ground != null) ground.transform.localScale = new Vector3(4f, 1f, 4f);

        CreatePortal("Portal_School", new Vector3(12f, 0f, 0f), new Vector3(3f, 2.5f, 2f),
            SceneNames.Island1SchoolExterior, "HubArrival", typeof(IslandTravelTrigger));
        CreatePortal("Portal_Home", new Vector3(12f, 0f, 6f), new Vector3(3f, 2.5f, 2f),
            SceneNames.Island2HomeExterior, "HubArrival", typeof(IslandTravelTrigger));
        CreatePortal("Portal_City", new Vector3(12f, 0f, -6f), new Vector3(3f, 2.5f, 2f),
            SceneNames.Island3CityExterior, "HubArrival", typeof(IslandTravelTrigger));

        var returnSpawn = GameObject.Find("Spawn_IslandReturn");
        if (returnSpawn == null)
        {
            returnSpawn = new GameObject("Spawn_IslandReturn");
            returnSpawn.transform.position = new Vector3(10f, 0.1f, 0f);
        }

        EnsureAuraAndVolume();
        var canvas = EnsureCanvas();
        BuildAuraHud(canvas.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddAllScenesToBuildSettings()
    {
        var scenes = new[]
        {
            "Assets/Scenes/MainMenuScene.unity",
            "Assets/Scenes/TestMainMenuScene.unity",
            "Assets/Scenes/CharacterSetupScene.unity",
            "Assets/Scenes/MainIslandScene.unity",
            "Assets/Scenes/ActivityAreaScene.unity",
            "Assets/Scenes/Island1SchoolExterior.unity",
            "Assets/Scenes/Island2HomeExterior.unity",
            "Assets/Scenes/Island3CityExterior.unity",
            "Assets/Scenes/Interior_AffirmationHall.unity",
            "Assets/Scenes/Interior_QuietLounge.unity",
            "Assets/Scenes/Interior_PlayerHome.unity",
            "Assets/Scenes/Interior_SafePavilion.unity",
            "Assets/Scenes/Interior_BottlePier.unity",
        };
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in scenes)
        {
            if (File.Exists(p) || p.Contains("MainMenu") || p.Contains("MainIsland") || p.Contains("Character") || p.Contains("Activity") || p.Contains("Test"))
                list.Add(new EditorBuildSettingsScene(p, true));
            else if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), p)))
                list.Add(new EditorBuildSettingsScene(p, true));
            else
                list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}
