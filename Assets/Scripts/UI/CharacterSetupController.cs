using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Character setup controller: two stages (personal info + clothing customization)
/// </summary>
public class CharacterSetupController : MonoBehaviour
{
    [Header("Stage A - Personal Info (page 1: name, birthday, gender, orientation; page 2: pronoun)")]
    [SerializeField] private GameObject personalInfoPanel;
    [SerializeField] private GameObject profileStep1Panel;
    [SerializeField] private GameObject profileStep2Panel;
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField birthdayInput;
    [SerializeField] private TMP_Dropdown genderDropdown;
    [SerializeField] private TMP_Dropdown orientationDropdown;
    [SerializeField] private TMP_Dropdown pronounDropdown;
    [SerializeField] private Button nextToStep2Button;
    [SerializeField] private Button nextToClothingButton;

    [Header("Stage B - Clothing Customization")]
    [SerializeField] private GameObject clothingPanel;
    [SerializeField] private GameObject characterPreview;
    [SerializeField] private TMP_Dropdown skinColorDropdown;
    [SerializeField] private TMP_Dropdown eyeTypeDropdown;
    [SerializeField] private TMP_Dropdown hairStyleDropdown;
    [SerializeField] private TMP_Dropdown topDropdown;
    [SerializeField] private TMP_Dropdown bottomDropdown;
    [SerializeField] private TMP_Dropdown shoesDropdown;
    [SerializeField] private TMP_Dropdown accessoriesDropdown;
    [SerializeField] private Button completeButton;

    [Header("Character Preview (Skin)")]
    [SerializeField] private Renderer characterRenderer;

    private PlayerData _playerData;

    private void Awake()
    {
        UITransition.Ensure();
        EnsureCharacterSetupUI();
        AutoFindReferences();
        _playerData = PlayerData.Load();
        ShowPersonalInfoPanel();
        SetupDropdowns();
        BindButtons();
        SoftButtonFeedback.AttachTo(nextToStep2Button);
        SoftButtonFeedback.AttachTo(nextToClothingButton);
        SoftButtonFeedback.AttachTo(completeButton);
    }

    private void EnsureCharacterSetupUI()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) return;
        if (GameObject.Find("ProfileStep1Panel") != null) return;

        var oldPersonal = GameObject.Find("PersonalInfoPanel");
        if (oldPersonal != null) Object.Destroy(oldPersonal);
        var oldCloth = GameObject.Find("ClothingPanel");
        if (oldCloth != null) Object.Destroy(oldCloth);

        CreatePersonalInfoPanel(canvas.transform);
        CreateClothingPanel(canvas.transform);
    }

    private GameObject CreateProfileStepPanel(Transform parent, string name)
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
        vlg.childControlHeight = vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        return go;
    }

    private void CreatePersonalInfoPanel(Transform canvas)
    {
        var root = CreatePanel(canvas, "PersonalInfoPanel", new Vector2(520, 520));

        var step1 = CreateProfileStepPanel(root.transform, "ProfileStep1Panel");
        CreateTitle(step1.transform, "Profile (1 of 2)");
        CreateInputRow(step1.transform, "NameRow", "Name");
        CreateInputRow(step1.transform, "BirthdayRow", "Birthday");
        CreateDropdownRow(step1.transform, "GenderRow", "Gender", new[] { "Select", "Male", "Female", "Other", "Prefer not to say" });
        CreateDropdownRow(step1.transform, "OrientationRow", "Orientation", new[] { "Select", "Heterosexual", "Homosexual", "Bisexual", "Pansexual", "Asexual", "Other", "Prefer not to say" });
        CreateButton(step1.transform, "NextButton", "Next");

        var step2 = CreateProfileStepPanel(root.transform, "ProfileStep2Panel");
        step2.SetActive(false);
        CreateTitle(step2.transform, "Profile (2 of 2)");
        CreateDropdownRow(step2.transform, "PronounRow", "Pronoun", new[] { "Select", "He/Him", "She/Her", "They/Them", "Ze/Zir", "Other" });
        CreateButton(step2.transform, "NextButton", "Next");
    }

    private void CreateClothingPanel(Transform canvas)
    {
        var panel = CreatePanel(canvas, "ClothingPanel", new Vector2(1000, 600));
        panel.SetActive(false);
        panel.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.18f, 0.98f);

        var leftPanel = CreatePanel(panel.transform, "CharacterPreview", Vector2.zero);
        var leftRect = leftPanel.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0, 0);
        leftRect.anchorMax = new Vector2(0.4f, 1);
        leftRect.offsetMin = new Vector2(20, 20);
        leftRect.offsetMax = new Vector2(-10, -20);
        leftPanel.GetComponent<Image>().color = new Color(0.25f, 0.22f, 0.2f, 1f);
        SetupCharacterPreview(leftPanel);

        var rightPanel = CreatePanel(panel.transform, "RightPanel", Vector2.zero);
        var rightRect = rightPanel.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.4f, 0);
        rightRect.anchorMax = Vector2.one;
        rightRect.offsetMin = new Vector2(10, 20);
        rightRect.offsetMax = new Vector2(-20, -20);
        rightPanel.GetComponent<Image>().color = new Color(0.18f, 0.18f, 0.22f, 0.98f);

        var scrollView = CreateScrollView(rightPanel.transform);
        var content = scrollView.transform.Find("Viewport/Content");
        if (content != null)
        {
            CreateTitle(content, "Clothing Customization");
            CreateDropdownRow(content, "Skin", "Skin", new[] { "Light", "Natural", "Dark" });
            CreateDropdownRow(content, "EyeType", "Eye Type", new[] { "Single Eyelid", "Double Eyelid", "Phoenix" });
            CreateDropdownRow(content, "Hair", "Hair", new[] { "Short", "Long Straight", "Curly", "Ponytail" });
            CreateDropdownRow(content, "Top", "Top", new[] { "T-Shirt", "Shirt", "Jacket" });
            CreateDropdownRow(content, "Bottom", "Bottom", new[] { "Shorts", "Pants", "Skirt" });
            CreateDropdownRow(content, "Shoes", "Shoes", new[] { "Sneakers", "Dress Shoes", "Sandals" });
            CreateDropdownRow(content, "Accessories", "Accessories", new[] { "None", "Glasses", "Hat", "Necklace" });
            CreateButton(content, "CompleteButton", "Complete");
        }
    }

    private GameObject _characterModel;
    private Renderer _characterRenderer;

    private void SetupCharacterPreview(GameObject panel)
    {
        var rt = new RenderTexture(512, 512, 16);
        var previewRoot = new GameObject("CharacterPreviewRoot");
        previewRoot.transform.position = new Vector3(100, 100, 100);

        var camGo = new GameObject("CharacterPreviewCamera");
        camGo.transform.SetParent(previewRoot.transform);
        var cam = camGo.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.22f, 0.2f, 1f);
        cam.cullingMask = 1 << 0;
        cam.orthographic = false;
        camGo.transform.localPosition = new Vector3(0, 1.5f, 4f);
        camGo.transform.LookAt(previewRoot.transform.position + Vector3.up * 1.5f);

        var charGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        charGo.name = "CharacterModel";
        charGo.transform.SetParent(previewRoot.transform);
        charGo.transform.localPosition = new Vector3(0, 1.5f, 0);
        charGo.transform.localScale = Vector3.one * 1.5f;
        _characterModel = charGo;
        _characterRenderer = charGo.GetComponent<Renderer>();

        var rawImage = new GameObject("PreviewTexture");
        rawImage.transform.SetParent(panel.transform, false);
        var rawRect = rawImage.AddComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = rawRect.offsetMax = Vector2.zero;
        var raw = rawImage.AddComponent<RawImage>();
        raw.texture = rt;
        raw.color = Color.white;

        var label = new GameObject("PreviewLabel");
        label.transform.SetParent(panel.transform, false);
        var labelRect = label.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0.15f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        var tmp = label.AddComponent<TextMeshProUGUI>();
        tmp.text = "Character Preview";
        tmp.fontSize = 20;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.9f, 0.85f, 0.8f, 1f);
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) tmp.font = font;
    }

    private GameObject CreateScrollView(Transform parent)
    {
        var sv = new GameObject("ClothingScrollView");
        sv.transform.SetParent(parent, false);
        var svRect = sv.AddComponent<RectTransform>();
        svRect.anchorMin = Vector2.zero;
        svRect.anchorMax = Vector2.one;
        svRect.offsetMin = svRect.offsetMax = Vector2.zero;
        var scroll = sv.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(sv.transform, false);
        var vpRect = viewport.AddComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = vpRect.offsetMax = Vector2.zero;
        viewport.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
        var contentVLG = content.AddComponent<VerticalLayoutGroup>();
        contentVLG.padding = new RectOffset(20, 20, 20, 20);
        contentVLG.spacing = 14;
        contentVLG.childControlHeight = contentVLG.childControlWidth = true;
        contentVLG.childForceExpandHeight = false;
        contentVLG.childForceExpandWidth = true;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = contentRect;
        scroll.viewport = vpRect;
        return sv;
    }

    private GameObject CreatePanel(Transform parent, string name, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = sizeDelta;
        go.AddComponent<CanvasRenderer>();
        go.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 0.95f);
        return go;
    }

    private void CreateTitle(Transform parent, string text)
    {
        var go = new GameObject("Title");
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 36;
        le.flexibleWidth = 1;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 24;
        tmp.alignment = TextAlignmentOptions.Center;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) tmp.font = font;
    }

    private void CreateInputRow(Transform parent, string name, string label)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>();
        row.AddComponent<LayoutElement>().preferredHeight = 44;

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(row.transform, false);
        var lr = labelGo.AddComponent<RectTransform>();
        lr.anchorMin = new Vector2(0, 0);
        lr.anchorMax = new Vector2(0.3f, 1);
        lr.offsetMin = lr.offsetMax = Vector2.zero;
        var lt = labelGo.AddComponent<TextMeshProUGUI>();
        lt.text = label;
        lt.fontSize = 18;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) lt.font = font;

        var inputGo = new GameObject("Input");
        inputGo.transform.SetParent(row.transform, false);
        var ir = inputGo.AddComponent<RectTransform>();
        ir.anchorMin = new Vector2(0.3f, 0);
        ir.anchorMax = Vector2.one;
        ir.offsetMin = new Vector2(10, 8);
        ir.offsetMax = new Vector2(-10, -8);
        inputGo.AddComponent<Image>().color = Color.white;
        var input = inputGo.AddComponent<TMP_InputField>();
        var textArea = new GameObject("TextArea");
        textArea.transform.SetParent(inputGo.transform, false);
        var taRect = textArea.AddComponent<RectTransform>();
        taRect.anchorMin = Vector2.zero;
        taRect.anchorMax = Vector2.one;
        taRect.offsetMin = new Vector2(10, 5);
        taRect.offsetMax = new Vector2(-10, -5);
        var tc = textArea.AddComponent<TextMeshProUGUI>();
        tc.fontSize = 16;
        tc.color = Color.black;
        if (font != null) tc.font = font;
        input.textViewport = taRect;
        input.textComponent = tc;
    }

    private void CreateDropdownRow(Transform parent, string name, string label, string[] options)
    {
        var row = new GameObject(name);
        row.transform.SetParent(parent, false);
        row.AddComponent<RectTransform>();
        row.AddComponent<LayoutElement>().preferredHeight = 44;

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(row.transform, false);
        var lr = labelGo.AddComponent<RectTransform>();
        lr.anchorMin = new Vector2(0, 0);
        lr.anchorMax = new Vector2(0.35f, 1);
        lr.offsetMin = lr.offsetMax = Vector2.zero;
        var lt = labelGo.AddComponent<TextMeshProUGUI>();
        lt.text = label;
        lt.fontSize = 18;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) lt.font = font;

        var dropGo = new GameObject("Dropdown");
        dropGo.transform.SetParent(row.transform, false);
        var dr = dropGo.AddComponent<RectTransform>();
        dr.anchorMin = new Vector2(0.35f, 0);
        dr.anchorMax = Vector2.one;
        dr.offsetMin = new Vector2(10, 8);
        dr.offsetMax = new Vector2(-10, -8);
        dropGo.AddComponent<Image>().color = Color.white;
        var drop = dropGo.AddComponent<TMP_Dropdown>();
        drop.ClearOptions();
        drop.AddOptions(new System.Collections.Generic.List<string>(options));
    }

    private Button CreateButton(Transform parent, string name, string text)
    {
        var btn = new GameObject(name);
        btn.transform.SetParent(parent, false);
        btn.AddComponent<RectTransform>();
        var le = btn.AddComponent<LayoutElement>();
        le.preferredWidth = 180;
        le.preferredHeight = 44;
        btn.AddComponent<Image>().color = new Color(0.25f, 0.45f, 0.85f, 1f);
        var button = btn.AddComponent<Button>();
        var textGo = new GameObject("Text");
        textGo.transform.SetParent(btn.transform, false);
        var tr = textGo.AddComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 18;
        tmp.alignment = TextAlignmentOptions.Center;
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) tmp.font = font;
        return button;
    }

    private void AutoFindReferences()
    {
        if (personalInfoPanel == null) personalInfoPanel = GameObject.Find("PersonalInfoPanel");
        if (clothingPanel == null) clothingPanel = GameObject.Find("ClothingPanel");
        var personal = personalInfoPanel != null ? personalInfoPanel.transform : null;
        var clothing = clothingPanel != null ? clothingPanel.transform : null;
        if (profileStep1Panel == null && personal != null) { var t = personal.Find("ProfileStep1Panel"); if (t != null) profileStep1Panel = t.gameObject; }
        if (profileStep2Panel == null && personal != null) { var t = personal.Find("ProfileStep2Panel"); if (t != null) profileStep2Panel = t.gameObject; }
        if (nameInput == null && personal != null) { var t = personal.Find("ProfileStep1Panel/NameRow/Input"); if (t != null) nameInput = t.GetComponent<TMP_InputField>(); }
        if (birthdayInput == null && personal != null) { var t = personal.Find("ProfileStep1Panel/BirthdayRow/Input"); if (t != null) birthdayInput = t.GetComponent<TMP_InputField>(); }
        if (genderDropdown == null && personal != null) { var t = personal.Find("ProfileStep1Panel/GenderRow/Dropdown"); if (t != null) genderDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (orientationDropdown == null && personal != null) { var t = personal.Find("ProfileStep1Panel/OrientationRow/Dropdown"); if (t != null) orientationDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (pronounDropdown == null && personal != null) { var t = personal.Find("ProfileStep2Panel/PronounRow/Dropdown"); if (t != null) pronounDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (nextToStep2Button == null && personal != null) { var t = personal.Find("ProfileStep1Panel/NextButton"); if (t != null) nextToStep2Button = t.GetComponent<Button>(); }
        if (nextToClothingButton == null && personal != null) { var t = personal.Find("ProfileStep2Panel/NextButton"); if (t != null) nextToClothingButton = t.GetComponent<Button>(); }
        if (characterPreview == null && clothing != null) { var t = clothing.Find("CharacterPreview"); characterPreview = t != null ? t.gameObject : null; }
        var content = clothing != null ? clothing.Find("RightPanel/ClothingScrollView/Viewport/Content") : null;
        if (content == null && clothing != null) { var right = clothing.Find("RightPanel"); content = right != null ? right.Find("ClothingScrollView/Viewport/Content") : null; }
        if (content == null && clothing != null) { var right = clothing.Find("RightPanel"); content = right; }
        if (completeButton == null && content != null) { var t = content.Find("CompleteButton"); if (t != null) completeButton = t.GetComponent<Button>(); }
        if (skinColorDropdown == null && content != null) { var t = content.Find("Skin/Dropdown"); if (t != null) skinColorDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (eyeTypeDropdown == null && content != null) { var t = content.Find("EyeType/Dropdown"); if (t != null) eyeTypeDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (hairStyleDropdown == null && content != null) { var t = content.Find("Hair/Dropdown"); if (t != null) hairStyleDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (topDropdown == null && content != null) { var t = content.Find("Top/Dropdown"); if (t != null) topDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (bottomDropdown == null && content != null) { var t = content.Find("Bottom/Dropdown"); if (t != null) bottomDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (shoesDropdown == null && content != null) { var t = content.Find("Shoes/Dropdown"); if (t != null) shoesDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (accessoriesDropdown == null && content != null) { var t = content.Find("Accessories/Dropdown"); if (t != null) accessoriesDropdown = t.GetComponent<TMP_Dropdown>(); }
        if (characterRenderer == null && characterPreview != null) characterRenderer = characterPreview.GetComponent<Renderer>();
    }

    private void SetupDropdowns()
    {
        if (personalInfoPanel == null || clothingPanel == null) return;

        if (genderDropdown != null && genderDropdown.options.Count == 0)
        {
            genderDropdown.AddOptions(new System.Collections.Generic.List<string> { "Select", "Male", "Female", "Other", "Prefer not to say" });
        }
        if (orientationDropdown != null && orientationDropdown.options.Count == 0)
        {
            orientationDropdown.AddOptions(new System.Collections.Generic.List<string> { "Select", "Heterosexual", "Homosexual", "Bisexual", "Pansexual", "Asexual", "Other", "Prefer not to say" });
        }
        if (pronounDropdown != null && pronounDropdown.options.Count == 0)
        {
            pronounDropdown.AddOptions(new System.Collections.Generic.List<string> { "Select", "He/Him", "She/Her", "They/Them", "Ze/Zir", "Other" });
        }

        var skinOpts = new System.Collections.Generic.List<string> { "Light", "Natural", "Dark" };
        var eyeOpts = new System.Collections.Generic.List<string> { "Single Eyelid", "Double Eyelid", "Phoenix" };
        var hairOpts = new System.Collections.Generic.List<string> { "Short", "Long Straight", "Curly", "Ponytail" };
        var topOpts = new System.Collections.Generic.List<string> { "T-Shirt", "Shirt", "Jacket" };
        var bottomOpts = new System.Collections.Generic.List<string> { "Shorts", "Pants", "Skirt" };
        var shoesOpts = new System.Collections.Generic.List<string> { "Sneakers", "Dress Shoes", "Sandals" };
        var accOpts = new System.Collections.Generic.List<string> { "None", "Glasses", "Hat", "Necklace" };
        if (skinColorDropdown != null && skinColorDropdown.options.Count == 0) skinColorDropdown.AddOptions(skinOpts);
        if (eyeTypeDropdown != null && eyeTypeDropdown.options.Count == 0) eyeTypeDropdown.AddOptions(eyeOpts);
        if (hairStyleDropdown != null && hairStyleDropdown.options.Count == 0) hairStyleDropdown.AddOptions(hairOpts);
        if (topDropdown != null && topDropdown.options.Count == 0) topDropdown.AddOptions(topOpts);
        if (bottomDropdown != null && bottomDropdown.options.Count == 0) bottomDropdown.AddOptions(bottomOpts);
        if (shoesDropdown != null && shoesDropdown.options.Count == 0) shoesDropdown.AddOptions(shoesOpts);
        if (accessoriesDropdown != null && accessoriesDropdown.options.Count == 0) accessoriesDropdown.AddOptions(accOpts);
    }

    private void BindButtons()
    {
        if (nextToStep2Button != null)
            nextToStep2Button.onClick.AddListener(OnNextToStep2);

        if (nextToClothingButton != null)
            nextToClothingButton.onClick.AddListener(OnNextToClothing);

        if (completeButton != null)
            completeButton.onClick.AddListener(OnComplete);

        if (skinColorDropdown != null)
            skinColorDropdown.onValueChanged.AddListener(OnSkinColorChanged);
    }

    private void ShowPersonalInfoPanel()
    {
        if (clothingPanel != null) clothingPanel.SetActive(false);
        if (personalInfoPanel != null)
        {
            personalInfoPanel.SetActive(true);
            UITransition.Ensure().ShowPanel(personalInfoPanel, 0.28f);
        }
        if (profileStep1Panel != null) profileStep1Panel.SetActive(true);
        if (profileStep2Panel != null) profileStep2Panel.SetActive(false);
    }

    private void ShowClothingPanel()
    {
        var transition = UITransition.Ensure();
        if (personalInfoPanel != null)
        {
            transition.HidePanel(personalInfoPanel, 0.18f, () =>
            {
                if (clothingPanel != null) transition.ShowPanel(clothingPanel, 0.28f);
            });
        }
        else if (clothingPanel != null)
        {
            transition.ShowPanel(clothingPanel, 0.28f);
        }
    }

    private void OnNextToStep2()
    {
        var transition = UITransition.Ensure();
        if (profileStep1Panel != null)
        {
            transition.HidePanel(profileStep1Panel, 0.16f, () =>
            {
                if (profileStep2Panel != null) transition.ShowPanel(profileStep2Panel, 0.22f);
            });
        }
        else if (profileStep2Panel != null)
        {
            transition.ShowPanel(profileStep2Panel, 0.22f);
        }
    }

    private void OnNextToClothing()
    {
        // Save personal info
        _playerData.playerName = nameInput != null ? nameInput.text : "";
        _playerData.birthday = birthdayInput != null ? birthdayInput.text : "";
        _playerData.gender = genderDropdown != null && genderDropdown.options.Count > 0 
            ? genderDropdown.options[genderDropdown.value].text : "";
        _playerData.sexualOrientation = orientationDropdown != null && orientationDropdown.options.Count > 0 
            ? orientationDropdown.options[orientationDropdown.value].text : "";
        _playerData.pronoun = pronounDropdown != null && pronounDropdown.options.Count > 0 
            ? pronounDropdown.options[pronounDropdown.value].text : "";

        ShowClothingPanel();
    }

    private void OnComplete()
    {
        // Save clothing options
        _playerData.skinColorIndex = skinColorDropdown != null ? skinColorDropdown.value : 0;
        _playerData.eyeTypeIndex = eyeTypeDropdown != null ? eyeTypeDropdown.value : 0;
        _playerData.hairStyleIndex = hairStyleDropdown != null ? hairStyleDropdown.value : 0;
        _playerData.topIndex = topDropdown != null ? topDropdown.value : 0;
        _playerData.bottomIndex = bottomDropdown != null ? bottomDropdown.value : 0;
        _playerData.shoesIndex = shoesDropdown != null ? shoesDropdown.value : 0;
        _playerData.accessoriesIndex = accessoriesDropdown != null ? accessoriesDropdown.value : 0;

        _playerData.Save();
        PlayerData.SetFirstTimeSetupComplete();

        UITransition.GoToScene(SceneNames.MainIsland);
    }

    private void OnSkinColorChanged(int index)
    {
        var renderer = characterRenderer != null ? characterRenderer : _characterRenderer;
        if (renderer != null && renderer.material != null)
        {
            Color[] colors = { new Color(1f, 0.87f, 0.77f), new Color(0.8f, 0.65f, 0.5f), new Color(0.55f, 0.37f, 0.25f) };
            renderer.material.color = index < colors.Length ? colors[index] : colors[0];
        }
    }
}
