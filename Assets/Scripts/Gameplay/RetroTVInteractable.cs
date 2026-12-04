using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 復古電視：距離內按 E 或（滑鼠）點擊碰撞體開啟三選一 UI；三個選項提供 UnityEvent 擴充點。
/// </summary>
public class RetroTVInteractable : Interactable
{
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Button optionButtonA;
    [SerializeField] private Button optionButtonB;
    [SerializeField] private Button optionButtonC;
    [SerializeField] private Button closeButton;
    [SerializeField] private Camera raycastCamera;

    public UnityEngine.Events.UnityEvent onOptionA;
    public UnityEngine.Events.UnityEvent onOptionB;
    public UnityEngine.Events.UnityEvent onOptionC;

    private bool _menuVisible;

    protected override void Start()
    {
        base.Start();
        if (raycastCamera == null)
            raycastCamera = Camera.main;

        optionsPanel = GameObject.Find("RetroTVOptionsPanel");
        if (optionButtonA == null) optionButtonA = FindButton("RetroTVOptBtnA");
        if (optionButtonB == null) optionButtonB = FindButton("RetroTVOptBtnB");
        if (optionButtonC == null) optionButtonC = FindButton("RetroTVOptBtnC");
        if (closeButton == null) closeButton = FindButton("RetroTVCloseBtn");

        if (optionsPanel == null)
            BuildOptionsPanel();

        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (optionButtonA != null)
            optionButtonA.onClick.AddListener(() =>
            {
                Debug.Log("[RetroTV] 選項 A");
                onOptionA?.Invoke();
            });
        if (optionButtonB != null)
            optionButtonB.onClick.AddListener(() =>
            {
                Debug.Log("[RetroTV] 選項 B");
                onOptionB?.Invoke();
            });
        if (optionButtonC != null)
            optionButtonC.onClick.AddListener(() =>
            {
                Debug.Log("[RetroTV] 選項 C");
                onOptionC?.Invoke();
            });
        if (closeButton != null)
            closeButton.onClick.AddListener(CloseMenu);
    }

    private static Button FindButton(string goName)
    {
        var g = GameObject.Find(goName);
        return g != null ? g.GetComponent<Button>() : null;
    }

    protected override void Update()
    {
        base.Update();
        if (_player == null) return;

        var inRange = Vector3.Distance(transform.position, _player.transform.position) <= interactDistance;
        if (inRange && Input.GetMouseButtonDown(0) && !_menuVisible)
        {
            var cam = raycastCamera != null ? raycastCamera : Camera.main;
            if (cam == null) return;
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out var hit, 30f)) return;
            var t = hit.collider != null ? hit.collider.transform : null;
            if (t == null) return;
            if (t == transform || t.IsChildOf(transform))
                OpenMenu();
        }
    }

    protected override void OnInteract()
    {
        if (!_menuVisible)
            OpenMenu();
    }

    private void OpenMenu()
    {
        _menuVisible = true;
        if (optionsPanel != null)
            optionsPanel.SetActive(true);
    }

    private void CloseMenu()
    {
        _menuVisible = false;
        if (optionsPanel != null)
            optionsPanel.SetActive(false);
    }

    private void BuildOptionsPanel()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogWarning("[RetroTV] 找不到 Canvas，無法建立 UI。");
            return;
        }

        optionsPanel = new GameObject("RetroTVOptionsPanel");
        optionsPanel.transform.SetParent(canvas.transform, false);

        var bgRect = optionsPanel.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var bg = optionsPanel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);
        bg.raycastTarget = true;

        var box = new GameObject("Inner");
        box.transform.SetParent(optionsPanel.transform, false);
        var boxRect = box.AddComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(420f, 340f);
        boxRect.anchoredPosition = Vector2.zero;

        var boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(0.12f, 0.12f, 0.14f, 1f);
        boxImg.raycastTarget = false;

        MakeTitle(box.transform, "復古電視");

        optionButtonA = MakeButton(box.transform, "RetroTVOptBtnA", "選項 A", new Vector2(0f, 40f));
        optionButtonB = MakeButton(box.transform, "RetroTVOptBtnB", "選項 B", new Vector2(0f, -40f));
        optionButtonC = MakeButton(box.transform, "RetroTVOptBtnC", "選項 C", new Vector2(0f, -120f));
        closeButton = MakeButton(box.transform, "RetroTVCloseBtn", "關閉", new Vector2(0f, -210f));
    }

    private static void MakeTitle(Transform parent, string title)
    {
        var t = new GameObject("Title");
        t.transform.SetParent(parent, false);
        var rt = t.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -28f);
        rt.sizeDelta = new Vector2(380f, 44f);

        var tmp = t.AddComponent<TextMeshProUGUI>();
        tmp.text = title;
        tmp.fontSize = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
    }

    private static Button MakeButton(Transform parent, string goName, string label, Vector2 anchored)
    {
        var bgo = new GameObject(goName);
        bgo.transform.SetParent(parent, false);
        var rt = bgo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(300f, 44f);
        rt.anchoredPosition = anchored;

        var img = bgo.AddComponent<Image>();
        img.color = new Color(0.28f, 0.32f, 0.4f, 1f);

        var btn = bgo.AddComponent<Button>();

        var tgo = new GameObject("Text");
        tgo.transform.SetParent(bgo.transform, false);
        var trt = tgo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var tmp = tgo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.alignment = TextAlignmentOptions.Center;

        return btn;
    }
}

