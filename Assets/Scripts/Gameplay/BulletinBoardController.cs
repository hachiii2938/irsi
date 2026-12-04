using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 公告欄：靠近按 E 或點 HUD「公告欄」進入 soft 公告欄界面。
/// </summary>
public class BulletinBoardController : Interactable
{
    [SerializeField] private GameObject bulletinMenuPanel;
    [SerializeField] private Button characterSetupButton;
    [SerializeField] private Button moodButton;
    [SerializeField] private Button messageBoardButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject moodPanel;
    [SerializeField] private GameObject messageBoardPanel;

    private bool _menuVisible;
    private Button _hudBulletinButton;

    protected override void Start()
    {
        base.Start();
        UITransition.Ensure();
        EnsureSoftUi();
        WireButtons();
    }

    private void EnsureSoftUi()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        // Always rebuild soft panels so old dark IRSI panels are gone.
        var panels = IrisSoftBulletinUI.Ensure(canvas.transform);
        bulletinMenuPanel = panels.Menu;
        moodPanel = panels.Mood;
        messageBoardPanel = panels.Share;
        characterSetupButton = panels.CharSetupBtn;
        moodButton = panels.MoodBtn;
        messageBoardButton = panels.ShareBtn;
        closeButton = panels.CloseBtn;

        EnsureHudButton(canvas.transform);
    }

    private void EnsureHudButton(Transform canvas)
    {
        var existing = GameObject.Find("HudBulletinBtn");
        if (existing != null) Object.Destroy(existing);

        _hudBulletinButton = IrisSoftUI.SoftPillButton(
            canvas,
            "HudBulletinBtn",
            "公告欄",
            new Vector2(150, 56),
            new Color(1f, 1f, 1f, 0.78f));
        var rect = _hudBulletinButton.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(56, -48);
        _hudBulletinButton.onClick.AddListener(OpenMenu);
    }

    private void WireButtons()
    {
        if (characterSetupButton != null)
        {
            characterSetupButton.onClick.RemoveAllListeners();
            characterSetupButton.onClick.AddListener(OnCharacterSetup);
        }
        if (moodButton != null)
        {
            moodButton.onClick.RemoveAllListeners();
            moodButton.onClick.AddListener(OnMoodClicked);
        }
        if (messageBoardButton != null)
        {
            messageBoardButton.onClick.RemoveAllListeners();
            messageBoardButton.onClick.AddListener(OnMessageBoardClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseMenu);
        }
    }

    protected override void Update()
    {
        base.Update();
        if (_player == null) return;

        bool inRange = Vector3.Distance(transform.position, _player.transform.position) <= interactDistance;
        if (inRange && Input.GetKeyDown(interactKey) && !_menuVisible)
            OpenMenu();
    }

    protected override void OnInteract()
    {
        if (!_menuVisible)
            OpenMenu();
    }

    private void OpenMenu()
    {
        _menuVisible = true;
        if (bulletinMenuPanel != null)
            UITransition.Ensure().ShowPanel(bulletinMenuPanel);
    }

    private void CloseMenu()
    {
        _menuVisible = false;
        var transition = UITransition.Ensure();
        if (bulletinMenuPanel != null && bulletinMenuPanel.activeSelf)
            transition.HidePanel(bulletinMenuPanel);
        if (moodPanel != null && moodPanel.activeSelf)
            transition.HidePanel(moodPanel);
        if (messageBoardPanel != null && messageBoardPanel.activeSelf)
            transition.HidePanel(messageBoardPanel);
    }

    private void OnCharacterSetup()
    {
        UITransition.GoToScene(SceneNames.CharacterSetup);
    }

    private void OnMoodClicked()
    {
        var transition = UITransition.Ensure();
        if (bulletinMenuPanel != null)
        {
            transition.HidePanel(bulletinMenuPanel, 0.16f, () =>
            {
                _menuVisible = false;
                if (moodPanel != null) transition.ShowPanel(moodPanel);
            });
        }
        else if (moodPanel != null)
        {
            transition.ShowPanel(moodPanel);
        }
    }

    private void OnMessageBoardClicked()
    {
        var transition = UITransition.Ensure();
        if (bulletinMenuPanel != null)
        {
            transition.HidePanel(bulletinMenuPanel, 0.16f, () =>
            {
                _menuVisible = false;
                if (messageBoardPanel != null) transition.ShowPanel(messageBoardPanel);
            });
        }
        else if (messageBoardPanel != null)
        {
            transition.ShowPanel(messageBoardPanel);
        }
    }
}
