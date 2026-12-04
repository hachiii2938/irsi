using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds Figma-style bulletin menu, mood station, and share wall panels on the island canvas.
/// </summary>
public static class IrisSoftBulletinUI
{
    public struct Panels
    {
        public GameObject Menu;
        public GameObject Mood;
        public GameObject Share;
        public Button CharSetupBtn;
        public Button MoodBtn;
        public Button ShareBtn;
        public Button CloseBtn;
    }

    public static Panels Ensure(Transform canvas)
    {
        IrisSoftUI.DestroyNamed(
            "BulletinMenuPanel", "MoodPanel", "MessageBoardPanel",
            "CharSetupBtn", "MoodBtn", "MsgBoardBtn", "CloseBtn");

        var panels = new Panels();
        panels.Menu = BuildMenu(canvas, out panels.CharSetupBtn, out panels.MoodBtn, out panels.ShareBtn, out panels.CloseBtn);
        panels.Mood = BuildMoodPanel(canvas);
        panels.Share = BuildSharePanel(canvas);
        panels.Menu.SetActive(false);
        panels.Mood.SetActive(false);
        panels.Share.SetActive(false);
        return panels;
    }

    private static GameObject BuildMenu(
        Transform canvas,
        out Button charSetup,
        out Button mood,
        out Button share,
        out Button close)
    {
        var root = new GameObject("BulletinMenuPanel");
        root.transform.SetParent(canvas, false);
        var rootRect = root.AddComponent<RectTransform>();
        IrisSoftUI.Stretch(rootRect);

        var art = IrisSoftUI.LoadUiSprite("BulletinBoard_Menu");
        if (art != null)
        {
            var bg = IrisSoftUI.FullScreenImage(root.transform, "MenuArt", Color.white, true);
            bg.sprite = art;
            // Hit targets aligned to Figma 09 card buttons (center stack).
            share = IrisSoftUI.InvisibleHit(root.transform, "MsgBoardBtn", new Vector2(260, 70));
            share.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 95);
            charSetup = IrisSoftUI.InvisibleHit(root.transform, "CharSetupBtn", new Vector2(260, 70));
            charSetup.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 15);
            mood = IrisSoftUI.InvisibleHit(root.transform, "MoodBtn", new Vector2(280, 70));
            mood.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -65);
            close = IrisSoftUI.InvisibleHit(root.transform, "CloseBtn", new Vector2(200, 70));
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -145);
            return root;
        }

        IrisSoftUI.FullScreenImage(root.transform, "Dim", IrisSoftUI.OverlayDim, true);
        var card = IrisSoftUI.SoftCard(root.transform, "MenuCard", new Vector2(480, 460));
        IrisSoftUI.Label(card.transform, "Title", "公告欄", 36f, IrisSoftUI.Ink).rectTransform.anchoredPosition = new Vector2(0, 170);

        share = IrisSoftUI.SoftPillButton(card.transform, "MsgBoardBtn", "分享牆", new Vector2(220, 56), new Color(1f, 1f, 1f, 0.9f));
        share.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
        charSetup = IrisSoftUI.SoftPillButton(card.transform, "CharSetupBtn", "自訂角色", new Vector2(220, 56), new Color(1f, 1f, 1f, 0.9f));
        charSetup.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 10);
        mood = IrisSoftUI.SoftPillButton(card.transform, "MoodBtn", "心情收集站", new Vector2(220, 56), new Color(1f, 1f, 1f, 0.9f));
        mood.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -60);
        close = IrisSoftUI.SoftPillButton(card.transform, "CloseBtn", "關閉", new Vector2(160, 52), new Color(0.95f, 0.55f, 0.70f, 0.55f));
        close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -140);
        return root;
    }

    private static GameObject BuildMoodPanel(Transform canvas)
    {
        var root = new GameObject("MoodPanel");
        root.transform.SetParent(canvas, false);
        var rootRect = root.AddComponent<RectTransform>();
        IrisSoftUI.Stretch(rootRect);

        IrisSoftUI.FullScreenImage(root.transform, "MoodBg", IrisSoftUI.BgGradientTop);
        IrisSoftUI.SoftBlob(root.transform, "blobA", new Vector2(-700, 360), new Vector2(420, 360), new Color(1f, 0.75f, 0.65f, 0.22f));
        IrisSoftUI.SoftBlob(root.transform, "blobB", new Vector2(740, 200), new Vector2(500, 420), new Color(0.45f, 0.72f, 0.95f, 0.18f));

        IrisSoftUI.Label(root.transform, "Title", "心情收集站", 40f, IrisSoftUI.Ink).rectTransform.anchoredPosition = new Vector2(0, 460);
        IrisSoftUI.Label(root.transform, "Hint", "點一下小球，收集今天的心情", 18f, IrisSoftUI.SoftInk).rectTransform.anchoredPosition = new Vector2(0, 410);

        var bowl = IrisSoftUI.SoftCard(root.transform, "mood/bowl", new Vector2(720, 720));
        bowl.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.42f);

        string[] keys = { "Happy", "Calm", "Sad", "Excited", "Anxious", "Angry" };
        string[] labels = { "開心", "平靜", "難過", "興奮", "焦慮", "生氣" };
        Color[] colors =
        {
            IrisSoftUI.SoftLemon, IrisSoftUI.SoftMint, IrisSoftUI.SoftBlue,
            IrisSoftUI.SoftPink, IrisSoftUI.SoftLilac, IrisSoftUI.SoftCoral
        };

        var buttons = new Button[keys.Length];
        float orbit = 210f;
        float ball = 118f;
        for (int i = 0; i < keys.Length; i++)
        {
            float angle = (i / (float)keys.Length) * Mathf.PI * 2f - Mathf.PI * 0.5f;
            var btn = IrisSoftUI.SoftPillButton(bowl.transform, "Mood_" + keys[i], labels[i], new Vector2(ball, ball), colors[i]);
            btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(Mathf.Cos(angle) * orbit, Mathf.Sin(angle) * orbit);
            // Make circular-ish by equal size; text already centered.
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                bool light = i == 0 || i == 1;
                tmp.color = light ? IrisSoftUI.Ink : Color.white;
                tmp.fontSize = 22;
            }
            buttons[i] = btn;
        }

        var selected = IrisSoftUI.Label(bowl.transform, "SelectedMoodLabel", "", 18f, IrisSoftUI.Ink);
        selected.rectTransform.anchoredPosition = Vector2.zero;

        var back = IrisSoftUI.SoftPillButton(root.transform, "MoodBackBtn", "返回", new Vector2(140, 54), new Color(1f, 1f, 1f, 0.75f));
        back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -470);

        var binder = root.AddComponent<MoodSelectionBinder>();
        binder.Bind(buttons, keys, labels, back, root, selected);

        return root;
    }

    private static GameObject BuildSharePanel(Transform canvas)
    {
        var root = new GameObject("MessageBoardPanel");
        root.transform.SetParent(canvas, false);
        var rootRect = root.AddComponent<RectTransform>();
        IrisSoftUI.Stretch(rootRect);

        IrisSoftUI.FullScreenImage(root.transform, "Dim", IrisSoftUI.OverlayDim, true);

        var window = IrisSoftUI.SoftCard(root.transform, "window/share-wall", new Vector2(1100, 780));
        window.GetComponent<Image>().color = new Color(0.96f, 0.93f, 0.98f, 0.96f);

        var titleBar = new GameObject("titlebar");
        titleBar.transform.SetParent(window.transform, false);
        var tbRect = titleBar.AddComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0, 1);
        tbRect.anchorMax = new Vector2(1, 1);
        tbRect.pivot = new Vector2(0.5f, 1);
        tbRect.anchoredPosition = Vector2.zero;
        tbRect.sizeDelta = new Vector2(0, 48);
        titleBar.AddComponent<Image>().color = new Color(0.90f, 0.78f, 0.95f, 1f);
        IrisSoftUI.Label(titleBar.transform, "Title", "分享牆 — IRIS", 18f, IrisSoftUI.Ink);

        IrisSoftUI.Label(window.transform, "Heading", "同頻者分享牆", 22f, IrisSoftUI.Ink).rectTransform.anchoredPosition = new Vector2(-360, 300);

        var list = new GameObject("MessageList");
        list.transform.SetParent(window.transform, false);
        var listRect = list.AddComponent<RectTransform>();
        listRect.anchoredPosition = new Vector2(0, 20);
        listRect.sizeDelta = new Vector2(1020, 520);
        list.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f);
        var scroll = list.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(list.transform, false);
        var vpRect = viewport.AddComponent<RectTransform>();
        IrisSoftUI.Stretch(vpRect);
        viewport.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(18, 18, 18, 18);
        vlg.spacing = 12;
        vlg.childControlHeight = true;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRect;
        scroll.viewport = vpRect;

        var composer = new GameObject("Composer");
        composer.transform.SetParent(window.transform, false);
        var cRect = composer.AddComponent<RectTransform>();
        cRect.anchoredPosition = new Vector2(0, -320);
        cRect.sizeDelta = new Vector2(1020, 64);

        var inputGo = new GameObject("Input");
        inputGo.transform.SetParent(composer.transform, false);
        var iRect = inputGo.AddComponent<RectTransform>();
        iRect.anchorMin = new Vector2(0, 0.5f);
        iRect.anchorMax = new Vector2(0, 0.5f);
        iRect.pivot = new Vector2(0, 0.5f);
        iRect.anchoredPosition = new Vector2(0, 0);
        iRect.sizeDelta = new Vector2(880, 52);
        inputGo.AddComponent<Image>().color = Color.white;
        var input = inputGo.AddComponent<TMP_InputField>();
        var textArea = new GameObject("TextArea");
        textArea.transform.SetParent(inputGo.transform, false);
        var taRect = textArea.AddComponent<RectTransform>();
        IrisSoftUI.Stretch(taRect);
        taRect.offsetMin = new Vector2(14, 8);
        taRect.offsetMax = new Vector2(-14, -8);
        var placeholder = IrisSoftUI.Label(textArea.transform, "Placeholder", "寫下一則分享…", 16f, IrisSoftUI.SoftInk, TextAlignmentOptions.Left);
        placeholder.fontStyle = FontStyles.Normal;
        var text = IrisSoftUI.Label(textArea.transform, "Text", "", 16f, IrisSoftUI.Ink, TextAlignmentOptions.Left);
        text.fontStyle = FontStyles.Normal;
        text.raycastTarget = true;
        input.textViewport = taRect;
        input.textComponent = text;
        input.placeholder = placeholder;

        var send = IrisSoftUI.SoftPillButton(composer.transform, "SendButton", "發布", new Vector2(100, 48), IrisSoftUI.SoftPink);
        send.GetComponent<RectTransform>().anchoredPosition = new Vector2(460, 0);

        var back = IrisSoftUI.SoftPillButton(window.transform, "MsgBackBtn", "返回", new Vector2(90, 40), new Color(1f, 1f, 1f, 0.8f));
        back.GetComponent<RectTransform>().anchoredPosition = new Vector2(470, 300);

        var binder = root.AddComponent<MessageBoardBinder>();
        binder.Bind(input, send, content.transform, back, root);

        return root;
    }
}
