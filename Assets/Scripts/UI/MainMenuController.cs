using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Soft Figma-style main menu. Uses exported Figma art as the look; hit areas stay clickable.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject welcomePanel;
    [SerializeField] private Button titleButton;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private Button startButton;

    private bool _isFirstTime;
    private Button _logoButton;

    private void Awake()
    {
        UITransition.Ensure();
        BuildSoftMainMenu();
        _isFirstTime = !PlayerData.HasCompletedFirstTimeSetup();
        SetupUI();
    }

    private void BuildSoftMainMenu()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        IrisSoftUI.DestroyNamed(
            "WelcomePanel", "StartPanel", "IRISTitle", "TitleButton",
            "SoftMainMenuRoot", "MainMenuBg");

        var root = new GameObject("SoftMainMenuRoot");
        root.transform.SetParent(canvas.transform, false);
        IrisSoftUI.Stretch(root.AddComponent<RectTransform>());

        var bg = IrisSoftUI.FullScreenImage(root.transform, "MainMenuBg", Color.white);
        var sprite = IrisSoftUI.LoadUiSprite("MainMenu_FirstVisit");
        if (sprite != null)
        {
            bg.sprite = sprite;
            bg.color = Color.white;
        }
        else
        {
            bg.color = IrisSoftUI.BgGradientTop;
            IrisSoftUI.SoftBlob(root.transform, "blob/peach", new Vector2(-720, 420), new Vector2(520, 420), new Color(1f, 0.75f, 0.65f, 0.35f));
            IrisSoftUI.SoftBlob(root.transform, "blob/sky", new Vector2(760, 380), new Vector2(640, 520), new Color(0.45f, 0.72f, 0.95f, 0.28f));
            IrisSoftUI.Label(root.transform, "BrandFallback", "IRIS", 96f, IrisSoftUI.Ink).rectTransform.anchoredPosition = new Vector2(0, 80);
        }

        // Large brand hit zone (Figma logo area).
        _logoButton = IrisSoftUI.InvisibleHit(root.transform, "LogoHit", new Vector2(780, 480));
        _logoButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);

        // First-visit bottom copy / CTA (art already has text when sprite exists).
        welcomePanel = new GameObject("WelcomePanel");
        welcomePanel.transform.SetParent(root.transform, false);
        var welcomeRect = welcomePanel.AddComponent<RectTransform>();
        welcomeRect.anchorMin = new Vector2(0.5f, 0f);
        welcomeRect.anchorMax = new Vector2(0.5f, 0f);
        welcomeRect.pivot = new Vector2(0.5f, 0f);
        welcomeRect.anchoredPosition = new Vector2(0, 40);
        welcomeRect.sizeDelta = new Vector2(720, 160);

        if (sprite == null)
        {
            IrisSoftUI.Label(welcomePanel.transform, "WelcomeTitle", "歡迎來到 IRIS", 42f, IrisSoftUI.Ink)
                .rectTransform.anchoredPosition = new Vector2(0, 60);
            IrisSoftUI.Label(welcomePanel.transform, "WelcomeHint", "點擊標題開始設定你的角色", 20f, IrisSoftUI.SoftInk)
                .rectTransform.anchoredPosition = new Vector2(0, 10);
        }

        titleButton = IrisSoftUI.InvisibleHit(welcomePanel.transform, "TitleButton", new Vector2(420, 120));
        titleButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 40);

        // Return visit.
        startPanel = new GameObject("StartPanel");
        startPanel.transform.SetParent(root.transform, false);
        var startRect = startPanel.AddComponent<RectTransform>();
        startRect.anchorMin = new Vector2(0.5f, 0f);
        startRect.anchorMax = new Vector2(0.5f, 0f);
        startRect.pivot = new Vector2(0.5f, 0f);
        startRect.anchoredPosition = new Vector2(0, 40);
        startRect.sizeDelta = new Vector2(720, 160);

        if (sprite == null)
        {
            IrisSoftUI.Label(startPanel.transform, "BackTitle", "歡迎回來", 42f, IrisSoftUI.Ink)
                .rectTransform.anchoredPosition = new Vector2(0, 50);
        }

        startButton = IrisSoftUI.SoftPillButton(startPanel.transform, "StartButton", "進入主島", new Vector2(220, 56), new Color(1f, 1f, 1f, 0.78f));
        startButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);

        startPanel.SetActive(false);
        welcomePanel.SetActive(true);
    }

    private void SetupUI()
    {
        if (_logoButton != null)
        {
            _logoButton.onClick.RemoveAllListeners();
            _logoButton.onClick.AddListener(_isFirstTime ? (UnityEngine.Events.UnityAction)OnTitleClicked : OnStartClicked);
        }

        if (_isFirstTime)
        {
            if (welcomePanel != null) welcomePanel.SetActive(true);
            if (startPanel != null) startPanel.SetActive(false);
            if (titleButton != null)
            {
                titleButton.onClick.RemoveAllListeners();
                titleButton.onClick.AddListener(OnTitleClicked);
            }
        }
        else
        {
            if (welcomePanel != null) welcomePanel.SetActive(false);
            if (startPanel != null) startPanel.SetActive(true);
            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(OnStartClicked);
            }
        }
    }

    private void OnTitleClicked()
    {
        UITransition.GoToScene(SceneNames.CharacterSetup);
    }

    private void OnStartClicked()
    {
        UITransition.GoToScene(SceneNames.MainIsland);
    }
}
