using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// IRSI 原型場景設定工具：執行 IRSI > Setup All Scenes 來建立所有場景內容
/// </summary>
public static class IRSI_SceneSetup
{
    [MenuItem("IRSI/Setup All Scenes")]
    public static void SetupAllScenes()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("IRSI 場景設定必須在編輯模式下執行。請先停止 Play 模式（點擊 Play 按鈕），再執行 IRSI > Setup All Scenes。");
            return;
        }

        SetupMainMenuScene();
        SetupCharacterSetupScene();
        SetupMainIslandScene();
        SetupActivityAreaScene();
        SetupTestMainMenuScene();
        AddScenesToBuildSettings();
        IRSI_IslandWorldSetup.BuildIslandWorld();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        Debug.Log("IRSI 場景設定完成！已開啟 MainMenuScene。按 Play 開始完整流程。");
    }

    [MenuItem("IRSI/Force Rebuild All Scenes")]
    public static void ForceRebuildAllScenes()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("請先停止 Play 模式。");
            return;
        }
        if (!EditorUtility.DisplayDialog("Force Rebuild", "將清除並重建所有場景內容，確定繼續？", "確定", "取消"))
            return;

        SetupMainMenuScene(force: true);
        SetupCharacterSetupScene(force: true);
        SetupMainIslandScene(force: true);
        SetupActivityAreaScene(force: true);
        SetupTestMainMenuScene(force: true);
        AddScenesToBuildSettings();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        Debug.Log("IRSI 強制重建完成！按 Play 開始。");
    }

    [MenuItem("IRSI/Verify Build Settings (Log)")]
    public static void VerifyBuildSettingsLog()
    {
        var scenes = EditorBuildSettings.scenes;
        Debug.Log($"[IRSI] Build Settings: {scenes.Length} scenes (index 0 = first scene at runtime)");
        for (var i = 0; i < scenes.Length; i++)
            Debug.Log($"  [{i}] {(scenes[i].enabled ? "ON " : "off")} {scenes[i].path}");
        Debug.Log($"[IRSI] Active Build Target: {EditorUserBuildSettings.activeBuildTarget}. " +
                  "Use File > Build Settings to switch WebGL or PC/Mac/Linux Standalone, then Build.");
    }

    [MenuItem("IRSI/Rebuild Character Setup Scene")]
    public static void RebuildCharacterSetupScene()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("請先停止 Play 模式。");
            return;
        }
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSetupScene.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas");
        foreach (var name in new[] { "PersonalInfoPanel", "ClothingPanel", "CharacterSetupController" })
        {
            var obj = GameObject.Find(name);
            while (obj != null) { Object.DestroyImmediate(obj); obj = GameObject.Find(name); }
        }
        EnsureCameraAndLight();
        var c = canvas != null ? canvas : EnsureCanvas();
        FixCanvasForOverlay(c);
        var rect = c.GetComponent<RectTransform>();
        if (rect != null) { rect.localScale = Vector3.one; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        CreateCharacterSetupUI(c);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Character Setup 場景已重建完成。");
    }

    [MenuItem("IRSI/Set All UI to English")]
    public static void SetAllUIToEnglish()
    {
        if (Application.isPlaying) return;
        var textMap = new System.Collections.Generic.Dictionary<string, string>
        {
            { "歡迎來到 IRSI！點擊標題開始設定你的角色", "Welcome to IRSI! Click the title to set up your character." },
            { "開始遊戲", "Start Game" },
            { "角色設定", "Character Setup" },
            { "今日心情", "Today's Mood" },
            { "留言板", "Message Board" },
            { "關閉", "Close" },
            { "返回主島", "Return to Island" },
            { "進入主島", "Enter Island" },
            { "重置進度", "Reset Progress" }
        };
        var paths = new[] { "Assets/Scenes/MainMenuScene.unity", "Assets/Scenes/TestMainMenuScene.unity", "Assets/Scenes/CharacterSetupScene.unity", "Assets/Scenes/MainIslandScene.unity", "Assets/Scenes/ActivityAreaScene.unity" };
        int count = 0;
        foreach (var path in paths)
        {
            if (!System.IO.File.Exists(path)) continue;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                if (tmp.text != null && textMap.TryGetValue(tmp.text.Trim(), out var eng))
                {
                    tmp.text = eng;
                    count++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"IRSI: Set {count} UI texts to English.");
    }

    private static void SetupMainMenuScene(bool force = false)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        var canvas = GameObject.Find("Canvas");
        if (!force && GameObject.Find("MainMenuController") != null && canvas != null) return;

        EnsureCameraAndLight();
        canvas = EnsureCanvas();
        FixCanvasForOverlay(canvas);

        if (force)
        {
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                var t = canvas.transform.GetChild(i);
                if (t.name == "MainMenuController" || t.name == "WelcomePanel" || t.name == "StartPanel"
                    || t.name == "IRISTitle" || t.name == "TitleButton" || t.name == "SoftMainMenuRoot" || t.name == "MainMenuBg")
                    Object.DestroyImmediate(t.gameObject);
            }
        }
        CreateMainMenuUI(canvas);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupCharacterSetupScene(bool force = false)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CharacterSetupScene.unity", OpenSceneMode.Single);
        if (!force && GameObject.Find("CharacterSetupController") != null) return;

        EnsureCameraAndLight();
        var canvas = EnsureCanvas();
        FixCanvasForOverlay(canvas);

        if (force)
        {
            foreach (Transform t in canvas.transform)
            {
                if (t.name == "PersonalInfoPanel" || t.name == "ClothingPanel" || t.name == "CharacterSetupController")
                    Object.DestroyImmediate(t.gameObject);
            }
        }
        if (GameObject.Find("CharacterSetupController") == null)
            CreateCharacterSetupUI(canvas);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupMainIslandScene(bool force = false)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainIslandScene.unity", OpenSceneMode.Single);
        if (!force && GameObject.Find("Player") != null) return;

        if (force)
        {
            foreach (var go in new[] { "Player", "MainIsland", "BulletinBoard", "ActivityEntrance", "RoadToOtherIslands", "Canvas" })
            {
                var obj = GameObject.Find(go);
                if (obj != null) Object.DestroyImmediate(obj);
            }
        }

        EnsureCameraAndLight();
        CreateMainIsland();
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupActivityAreaScene(bool force = false)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/ActivityAreaScene.unity", OpenSceneMode.Single);
        if (!force && GameObject.Find("ActivityAreaController") != null) return;

        if (force)
        {
            foreach (var go in new[] { "ActivityAreaController", "ReturnButton", "Floor", "Canvas" })
            {
                var obj = GameObject.Find(go);
                if (obj != null) Object.DestroyImmediate(obj);
            }
        }

        EnsureCameraAndLight();
        var canvas = EnsureCanvas();
        FixCanvasForOverlay(canvas);
        CreateActivityAreaUI(canvas);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(2, 1, 2);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupTestMainMenuScene(bool force = false)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/TestMainMenuScene.unity", OpenSceneMode.Single);
        if (!force && GameObject.Find("TestMainMenuController") != null) return;

        if (force)
        {
            foreach (var go in new[] { "TestMainMenuController", "EnterIslandButton", "ResetButton" })
            {
                var obj = GameObject.Find(go);
                if (obj != null) Object.DestroyImmediate(obj);
            }
        }

        EnsureCameraAndLight();
        var canvas = EnsureCanvas();
        FixCanvasForOverlay(canvas);
        if (GameObject.Find("TestMainMenuController") == null)
            CreateTestMainMenuUI(canvas);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AssignTMPFont(TMP_Text tmp)
    {
        if (tmp == null) return;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) tmp.font = font;
    }

    private static void FixCanvasForOverlay(GameObject canvas)
    {
        if (canvas == null) return;
        var c = canvas.GetComponent<Canvas>();
        if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
        var rect = canvas.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    private static void CreateMainMenuUI(GameObject canvas)
    {
        // Soft Figma UI is built at runtime by MainMenuController (no dark IRSI panel).
        // Remove any leftover legacy chrome if Force Rebuild re-ran on an old scene.
        string[] legacy =
        {
            "WelcomePanel", "StartPanel", "IRISTitle", "TitleButton", "SoftMainMenuRoot", "MainMenuBg"
        };
        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            var child = canvas.transform.GetChild(i);
            for (int n = 0; n < legacy.Length; n++)
            {
                if (child.name == legacy[n])
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        if (Object.FindObjectOfType<MainMenuController>() == null)
        {
            var controller = new GameObject("MainMenuController");
            controller.transform.SetParent(canvas.transform, false);
            controller.AddComponent<MainMenuController>();
        }
    }

    private static void EnsureCameraAndLight()
    {
        if (Camera.main == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        if (GameObject.Find("Directional Light") == null)
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
        }
    }

    private static GameObject EnsureCanvas()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            canvas = new GameObject("Canvas");
            var rect = canvas.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var c = canvas.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvas.AddComponent<GraphicRaycaster>();
        }
        else
        {
            FixCanvasForOverlay(canvas);
        }
        if (GameObject.Find("EventSystem") == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        return canvas;
    }

    private static void CreateCharacterSetupUI(GameObject canvas)
    {
        var controller = new GameObject("CharacterSetupController");
        controller.AddComponent<CharacterSetupController>();

        var personalInfo = CreatePanel(canvas.transform, "PersonalInfoPanel");
        var personalRect = personalInfo.GetComponent<RectTransform>();
        personalRect.anchorMin = new Vector2(0.5f, 0.5f);
        personalRect.anchorMax = new Vector2(0.5f, 0.5f);
        personalRect.sizeDelta = new Vector2(520, 520);
        personalRect.anchoredPosition = Vector2.zero;

        var step1 = CreateProfileStepPanel(personalInfo.transform, "ProfileStep1Panel");
        var title1 = new GameObject("Title");
        title1.transform.SetParent(step1.transform, false);
        title1.AddComponent<RectTransform>();
        var titleLE1 = title1.AddComponent<LayoutElement>();
        titleLE1.preferredHeight = 36;
        titleLE1.flexibleWidth = 1;
        var titleTmp1 = title1.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(titleTmp1);
        titleTmp1.text = "Profile (1 of 2)";
        titleTmp1.fontSize = 24;
        titleTmp1.alignment = TextAlignmentOptions.Center;

        CreateInputRow(step1.transform, "NameRow", "Name");
        CreateInputRow(step1.transform, "BirthdayRow", "Birthday");
        CreateDropdownRow(step1.transform, "GenderRow", "Gender", new[] { "Select", "Male", "Female", "Other", "Prefer not to say" });
        CreateDropdownRow(step1.transform, "OrientationRow", "Orientation", new[] { "Select", "Heterosexual", "Homosexual", "Bisexual", "Pansexual", "Asexual", "Other", "Prefer not to say" });
        CreateButton(step1.transform, "NextButton", "Next");

        var step2 = CreateProfileStepPanel(personalInfo.transform, "ProfileStep2Panel");
        step2.SetActive(false);
        var title2 = new GameObject("Title");
        title2.transform.SetParent(step2.transform, false);
        title2.AddComponent<RectTransform>();
        var titleLE2 = title2.AddComponent<LayoutElement>();
        titleLE2.preferredHeight = 36;
        titleLE2.flexibleWidth = 1;
        var titleTmp2 = title2.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(titleTmp2);
        titleTmp2.text = "Profile (2 of 2)";
        titleTmp2.fontSize = 24;
        titleTmp2.alignment = TextAlignmentOptions.Center;

        CreateDropdownRow(step2.transform, "PronounRow", "Pronoun", new[] { "Select", "He/Him", "She/Her", "They/Them", "Ze/Zir", "Other" });
        CreateButton(step2.transform, "NextButton", "Next");

        var clothing = CreatePanel(canvas.transform, "ClothingPanel");
        clothing.SetActive(false);
        var clothingRect = clothing.GetComponent<RectTransform>();
        clothingRect.anchorMin = new Vector2(0.5f, 0.5f);
        clothingRect.anchorMax = new Vector2(0.5f, 0.5f);
        clothingRect.sizeDelta = new Vector2(850, 550);
        clothingRect.anchoredPosition = Vector2.zero;
        clothing.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f, 0.98f);

        var charPreview = CreatePanel(clothing.transform, "CharacterPreview");
        var charPreviewRect = charPreview.GetComponent<RectTransform>();
        charPreviewRect.anchorMin = new Vector2(0, 0);
        charPreviewRect.anchorMax = new Vector2(0.35f, 1);
        charPreviewRect.offsetMin = new Vector2(15, 15);
        charPreviewRect.offsetMax = new Vector2(-10, -15);
        charPreview.GetComponent<Image>().color = new Color(0.35f, 0.28f, 0.22f, 1f);
        var previewLabel = new GameObject("PreviewLabel");
        previewLabel.transform.SetParent(charPreview.transform, false);
        var previewLabelRect = previewLabel.AddComponent<RectTransform>();
        previewLabelRect.anchorMin = Vector2.zero;
        previewLabelRect.anchorMax = Vector2.one;
        previewLabelRect.offsetMin = previewLabelRect.offsetMax = Vector2.zero;
        var previewTmp = previewLabel.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(previewTmp);
        previewTmp.text = "Character Preview";
        previewTmp.fontSize = 22;
        previewTmp.alignment = TextAlignmentOptions.Center;
        previewTmp.color = new Color(0.9f, 0.85f, 0.8f, 1f);

        var rightPanel = CreatePanel(clothing.transform, "RightPanel");
        var rightRect = rightPanel.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.35f, 0);
        rightRect.anchorMax = Vector2.one;
        rightRect.offsetMin = new Vector2(10, 15);
        rightRect.offsetMax = new Vector2(-15, -15);
        rightPanel.GetComponent<Image>().color = new Color(0.22f, 0.22f, 0.28f, 0.98f);

        var scrollView = new GameObject("ClothingScrollView");
        scrollView.transform.SetParent(rightPanel.transform, false);
        var scrollRect = scrollView.AddComponent<RectTransform>();
        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = scrollRect.offsetMax = Vector2.zero;
        var scroll = scrollView.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollView.transform, false);
        var viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = viewportRect.offsetMax = Vector2.zero;
        viewport.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f);
        viewport.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;

        var content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        var contentVLG = content.AddComponent<VerticalLayoutGroup>();
        contentVLG.padding = new RectOffset(15, 15, 15, 15);
        contentVLG.spacing = 12;
        contentVLG.childAlignment = TextAnchor.UpperCenter;
        contentVLG.childControlHeight = true;
        contentVLG.childForceExpandHeight = false;
        contentVLG.childControlWidth = true;
        contentVLG.childForceExpandWidth = true;
        var contentFitter = content.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        scroll.content = contentRect;
        scroll.viewport = viewportRect;

        var clothingTitle = new GameObject("ClothingTitle");
        clothingTitle.transform.SetParent(content.transform, false);
        clothingTitle.AddComponent<RectTransform>();
        var clothingTitleLE = clothingTitle.AddComponent<LayoutElement>();
        clothingTitleLE.preferredHeight = 32;
        clothingTitleLE.flexibleWidth = 1;
        var clothingTitleTmp = clothingTitle.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(clothingTitleTmp);
        clothingTitleTmp.text = "Clothing Customization";
        clothingTitleTmp.fontSize = 22;
        clothingTitleTmp.alignment = TextAlignmentOptions.Center;

        CreateDropdownRow(content.transform, "Skin", "Skin", new[] { "Light", "Natural", "Dark" });
        CreateDropdownRow(content.transform, "EyeType", "Eye Type", new[] { "Single Eyelid", "Double Eyelid", "Phoenix" });
        CreateDropdownRow(content.transform, "Hair", "Hair", new[] { "Short", "Long Straight", "Curly", "Ponytail" });
        CreateDropdownRow(content.transform, "Top", "Top", new[] { "T-Shirt", "Shirt", "Jacket" });
        CreateDropdownRow(content.transform, "Bottom", "Bottom", new[] { "Shorts", "Pants", "Skirt" });
        CreateDropdownRow(content.transform, "Shoes", "Shoes", new[] { "Sneakers", "Dress Shoes", "Sandals" });
        CreateDropdownRow(content.transform, "Accessories", "Accessories", new[] { "None", "Glasses", "Hat", "Necklace" });
        CreateButton(content.transform, "CompleteButton", "Complete");
    }

    private static GameObject CreateProfileStepPanel(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        go.AddComponent<CanvasRenderer>();
        go.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 0.95f);
        var vlg = go.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 36, 36);
        vlg.spacing = 14;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlHeight = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth = true;
        vlg.childForceExpandWidth = true;
        return go;
    }

    private static GameObject CreatePanel(Transform parent, string name)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.AddComponent<CanvasRenderer>();
        var img = panel.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.25f, 0.95f);
        return panel;
    }

    private static void CreateInputRow(Transform parent, string name, string label)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        var rowRect = row.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0, 1);
        rowRect.anchorMax = new Vector2(1, 1);
        rowRect.pivot = new Vector2(0.5f, 1);
        var le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 40;
        le.flexibleWidth = 1;

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(row.transform, false);
        var labelRect = labelGo.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(0.3f, 1);
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var labelTmp = labelGo.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(labelTmp);
        labelTmp.text = label;
        labelTmp.fontSize = 18;
        labelTmp.raycastTarget = false;

        var inputGo = new GameObject("Input");
        inputGo.transform.SetParent(row.transform, false);
        var inputRect = inputGo.AddComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0.3f, 0);
        inputRect.anchorMax = new Vector2(1, 1);
        inputRect.offsetMin = new Vector2(10, 10);
        inputRect.offsetMax = new Vector2(-10, -10);
        inputGo.AddComponent<Image>().color = Color.white;
        var inputField = inputGo.AddComponent<TMP_InputField>();
        var textArea = new GameObject("TextArea");
        textArea.transform.SetParent(inputGo.transform, false);
        var textAreaRect = textArea.AddComponent<RectTransform>();
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(10, 5);
        textAreaRect.offsetMax = new Vector2(-10, -5);
        var textComp = textArea.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(textComp);
        textComp.fontSize = 16;
        textComp.color = Color.black;
        inputField.textViewport = textAreaRect;
        inputField.textComponent = textComp;
    }

    private static void CreateDropdownRow(Transform parent, string name, string label, string[] options)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        var rowRect = row.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0, 1);
        rowRect.anchorMax = new Vector2(1, 1);
        rowRect.pivot = new Vector2(0.5f, 1);
        var le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 40;
        le.flexibleWidth = 1;

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(row.transform, false);
        var labelRect = labelGo.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(0.3f, 1);
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var dropLabelTmp = labelGo.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(dropLabelTmp);
        dropLabelTmp.text = label;
        dropLabelTmp.raycastTarget = false;

        var dropdownGo = new GameObject("Dropdown");
        dropdownGo.transform.SetParent(row.transform, false);
        var dropRect = dropdownGo.AddComponent<RectTransform>();
        dropRect.anchorMin = new Vector2(0.3f, 0);
        dropRect.anchorMax = new Vector2(1, 1);
        dropRect.offsetMin = new Vector2(10, 10);
        dropRect.offsetMax = new Vector2(-10, -10);
        dropdownGo.AddComponent<Image>().color = Color.white;
        var dropdown = dropdownGo.AddComponent<TMP_Dropdown>();
        dropdown.ClearOptions();
        dropdown.AddOptions(new System.Collections.Generic.List<string>(options));
    }

    private static Button CreateButton(Transform parent, string name, string text)
    {
        var btn = new GameObject(name);
        btn.transform.SetParent(parent, false);
        var rect = btn.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(160, 40);
        var le = btn.AddComponent<LayoutElement>();
        le.preferredWidth = 160;
        le.preferredHeight = 40;
        btn.AddComponent<Image>().color = new Color(0.2f, 0.5f, 0.8f);
        var button = btn.AddComponent<Button>();
        var textGo = new GameObject("Text");
        textGo.transform.SetParent(btn.transform, false);
        var textRect = textGo.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        AssignTMPFont(tmp);
        tmp.text = text;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 18;
        tmp.raycastTarget = false;
        return button;
    }

    private static void CreateMainIsland()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0, 15, -10);
            cam.transform.rotation = Quaternion.Euler(60, 0, 0);
        }

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "MainIsland";
        ground.transform.localScale = new Vector3(2, 1, 2);

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Player.prefab");
        GameObject player;
        if (playerPrefab != null)
        {
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0, 0.1f, 0);
        }
        else
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = new Vector3(0, 0.5f, 0);
            player.AddComponent<CharacterController>();
            player.AddComponent<PlayerMovement>();
        }

        var bulletin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bulletin.name = "BulletinBoard";
        bulletin.transform.localScale = new Vector3(2, 2, 0.2f);
        bulletin.transform.position = new Vector3(5, bulletin.transform.localScale.y * 0.5f, 2);

        var activityEntrance = GameObject.CreatePrimitive(PrimitiveType.Cube);
        activityEntrance.name = "ActivityEntrance";
        activityEntrance.transform.localScale = new Vector3(2, 2, 2);
        activityEntrance.transform.position = new Vector3(-5, activityEntrance.transform.localScale.y * 0.5f, 2);
        var activityCollider = activityEntrance.GetComponent<Collider>();
        if (activityCollider != null) activityCollider.isTrigger = true;
        activityEntrance.AddComponent<ActivityEntranceTrigger>();

        // Island portals are added by IRSI > Build Island World

        var canvas = EnsureCanvas();
        FixCanvasForOverlay(canvas);
        // Soft bulletin / mood / share panels are built at runtime by BulletinBoardController.
        string[] legacyBulletin =
        {
            "BulletinMenuPanel", "MoodPanel", "MessageBoardPanel",
            "CharSetupBtn", "MoodBtn", "MsgBoardBtn", "CloseBtn", "HudBulletinBtn"
        };
        for (int i = canvas.transform.childCount - 1; i >= 0; i--)
        {
            var child = canvas.transform.GetChild(i);
            for (int n = 0; n < legacyBulletin.Length; n++)
            {
                if (child.name == legacyBulletin[n])
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        var bulletinCtrl = bulletin.AddComponent<BulletinBoardController>();
        var so = new SerializedObject(bulletinCtrl);
        so.FindProperty("interactDistance").floatValue = 5f;
        so.ApplyModifiedProperties();
    }

    private static void CreateActivityAreaUI(GameObject canvas)
    {
        var controller = new GameObject("ActivityAreaController");
        controller.AddComponent<ActivityAreaController>();
        var returnBtn = CreateButton(canvas.transform, "ReturnButton", "Return to Island");
        var so = new SerializedObject(controller.GetComponent<ActivityAreaController>());
        so.FindProperty("returnButton").objectReferenceValue = returnBtn;
        so.ApplyModifiedProperties();
    }

    private static void CreateTestMainMenuUI(GameObject canvas)
    {
        var controller = new GameObject("TestMainMenuController");
        controller.AddComponent<TestMainMenuController>();
        var enterBtn = CreateButton(canvas.transform, "EnterIslandButton", "Enter Island");
        var resetBtn = CreateButton(canvas.transform, "ResetButton", "Reset Progress");
        var so = new SerializedObject(controller.GetComponent<TestMainMenuController>());
        so.FindProperty("enterIslandButton").objectReferenceValue = enterBtn;
        so.FindProperty("resetProgressButton").objectReferenceValue = resetBtn;
        so.ApplyModifiedProperties();
    }

    private static void AddScenesToBuildSettings()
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
        var list = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>();
        foreach (var path in scenes)
            list.Add(new UnityEditor.EditorBuildSettingsScene(path, true));
        UnityEditor.EditorBuildSettings.scenes = list.ToArray();
    }
}
