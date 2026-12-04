using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 今日心情選擇介面：點選心情球會變白並寫入 TodayMood。
/// </summary>
public class MoodSelectionUI : MonoBehaviour
{
    [SerializeField] private Button[] moodButtons;
    [SerializeField] private string[] moodKeys = { "Happy", "Calm", "Sad", "Excited", "Anxious", "Angry" };
    [SerializeField] private string[] moodLabels = { "開心", "平靜", "難過", "興奮", "焦慮", "生氣" };
    [SerializeField] private Color[] moodColors =
    {
        new Color(0.98f, 0.85f, 0.4f),
        new Color(0.45f, 0.82f, 0.72f),
        new Color(0.4f, 0.55f, 0.9f),
        new Color(0.95f, 0.55f, 0.7f),
        new Color(0.75f, 0.65f, 0.95f),
        new Color(0.95f, 0.45f, 0.5f)
    };
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject parentPanelToClose;
    [SerializeField] private TextMeshProUGUI selectedLabel;

    private Color[] _baseColors;
    private Image[] _buttonImages;
    private int _selectedIndex = -1;

    private void Start()
    {
        EnsureMoodUiIfMissing();
        CacheButtonVisuals();
        BindButtons();
        SoftButtonFeedback.AttachTo(backButton);
        if (moodButtons != null)
        {
            for (int i = 0; i < moodButtons.Length; i++)
                SoftButtonFeedback.AttachTo(moodButtons[i]);
        }

        string today = PlayerPrefs.GetString("TodayMood", "");
        if (!string.IsNullOrEmpty(today) && moodKeys != null)
        {
            for (int i = 0; i < moodKeys.Length; i++)
            {
                if (moodKeys[i] == today)
                {
                    ApplySelectedVisual(i);
                    break;
                }
            }
        }
    }

    private void EnsureMoodUiIfMissing()
    {
        if (moodButtons != null && moodButtons.Length > 0) return;

        var existing = transform.Find("MoodBalls");
        if (existing == null)
            BuildDefaultMoodBalls();
        else
            CollectMoodButtons(existing);
    }

    private void BuildDefaultMoodBalls()
    {
        var root = new GameObject("MoodBalls");
        root.transform.SetParent(transform, false);
        var rootRect = root.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = Vector2.zero;
        rootRect.sizeDelta = new Vector2(520, 520);

        moodButtons = new Button[moodKeys.Length];
        float orbit = 170f;
        float ballSize = 96f;

        for (int i = 0; i < moodKeys.Length; i++)
        {
            float angle = (i / (float)moodKeys.Length) * Mathf.PI * 2f - Mathf.PI * 0.5f;
            var ball = new GameObject("Mood_" + moodKeys[i]);
            ball.transform.SetParent(root.transform, false);
            var rect = ball.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(ballSize, ballSize);
            rect.anchoredPosition = new Vector2(Mathf.Cos(angle) * orbit, Mathf.Sin(angle) * orbit);

            var img = ball.AddComponent<Image>();
            img.color = moodColors[i % moodColors.Length];
            var btn = ball.AddComponent<Button>();
            btn.targetGraphic = img;
            moodButtons[i] = btn;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(ball.transform, false);
            var tr = textGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = moodLabels != null && i < moodLabels.Length ? moodLabels[i] : moodKeys[i];
            tmp.fontSize = 22;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            bool light = i == 0 || i == 1;
            tmp.color = light ? new Color(0.16f, 0.23f, 0.28f) : Color.white;
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) tmp.font = font;
        }

        if (backButton == null)
        {
            var backGo = GameObject.Find("MoodBackBtn");
            if (backGo != null) backButton = backGo.GetComponent<Button>();
        }

        if (selectedLabel == null)
        {
            var labelGo = new GameObject("SelectedMoodLabel");
            labelGo.transform.SetParent(root.transform, false);
            var lr = labelGo.AddComponent<RectTransform>();
            lr.anchoredPosition = Vector2.zero;
            lr.sizeDelta = new Vector2(200, 36);
            selectedLabel = labelGo.AddComponent<TextMeshProUGUI>();
            selectedLabel.fontSize = 18;
            selectedLabel.alignment = TextAlignmentOptions.Center;
            selectedLabel.color = new Color(0.16f, 0.23f, 0.28f);
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) selectedLabel.font = font;
            selectedLabel.text = "";
        }
    }

    private void CollectMoodButtons(Transform root)
    {
        var buttons = root.GetComponentsInChildren<Button>(true);
        moodButtons = buttons;
    }

    private void CacheButtonVisuals()
    {
        if (moodButtons == null) return;
        _buttonImages = new Image[moodButtons.Length];
        _baseColors = new Color[moodButtons.Length];
        for (int i = 0; i < moodButtons.Length; i++)
        {
            if (moodButtons[i] == null) continue;
            _buttonImages[i] = moodButtons[i].GetComponent<Image>();
            if (_buttonImages[i] != null)
                _baseColors[i] = _buttonImages[i].color;
            else if (moodColors != null && i < moodColors.Length)
                _baseColors[i] = moodColors[i];
        }
    }

    private void BindButtons()
    {
        if (moodButtons == null || moodKeys == null) return;
        for (int i = 0; i < moodButtons.Length && i < moodKeys.Length; i++)
        {
            if (moodButtons[i] == null) continue;
            moodButtons[i].onClick.RemoveAllListeners();
            int index = i;
            moodButtons[i].onClick.AddListener(() => SelectMood(index));
        }

        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBack);
        }
    }

    private void SelectMood(int index)
    {
        if (moodKeys == null || index < 0 || index >= moodKeys.Length) return;

        ApplySelectedVisual(index);
        PlayerPrefs.SetString("TodayMood", moodKeys[index]);
        PlayerPrefs.Save();

        if (selectedLabel != null)
        {
            string label = moodLabels != null && index < moodLabels.Length ? moodLabels[index] : moodKeys[index];
            selectedLabel.text = "已選：" + label;
        }

        StartCoroutine(CloseAfterBeat());
    }

    private System.Collections.IEnumerator CloseAfterBeat()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        OnBack();
    }

    private void ApplySelectedVisual(int index)
    {
        _selectedIndex = index;
        if (_buttonImages == null) return;

        for (int i = 0; i < _buttonImages.Length; i++)
        {
            if (_buttonImages[i] == null) continue;
            bool selected = i == index;
            _buttonImages[i].color = selected ? Color.white : _baseColors[i];

            var tmp = _buttonImages[i].GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
                tmp.color = selected || i == 0 || i == 1
                    ? new Color(0.16f, 0.23f, 0.28f)
                    : Color.white;
        }
    }

    private void OnBack()
    {
        var transition = UITransition.Ensure();
        GameObject target = parentPanelToClose != null ? parentPanelToClose : gameObject;
        transition.HidePanel(target, 0.2f, () =>
        {
            if (parentPanelToClose != null && parentPanelToClose != gameObject)
                gameObject.SetActive(false);
        });
    }
}
