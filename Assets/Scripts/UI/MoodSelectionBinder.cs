using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runtime binder so soft-built mood UI works without Inspector wiring.
/// </summary>
public class MoodSelectionBinder : MonoBehaviour
{
    private Button[] _buttons;
    private string[] _keys;
    private string[] _labels;
    private Button _back;
    private GameObject _panel;
    private TextMeshProUGUI _selectedLabel;
    private Image[] _images;
    private Color[] _baseColors;
    private int _selected = -1;

    public void Bind(Button[] buttons, string[] keys, string[] labels, Button back, GameObject panel, TextMeshProUGUI selectedLabel)
    {
        _buttons = buttons;
        _keys = keys;
        _labels = labels;
        _back = back;
        _panel = panel;
        _selectedLabel = selectedLabel;

        _images = new Image[buttons.Length];
        _baseColors = new Color[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            _images[i] = buttons[i].GetComponent<Image>();
            _baseColors[i] = _images[i] != null ? _images[i].color : Color.white;
            int index = i;
            buttons[i].onClick.RemoveAllListeners();
            buttons[i].onClick.AddListener(() => Select(index));
            SoftButtonFeedback.AttachTo(buttons[i]);
        }

        if (_back != null)
        {
            _back.onClick.RemoveAllListeners();
            _back.onClick.AddListener(Close);
            SoftButtonFeedback.AttachTo(_back);
        }

        string today = PlayerPrefs.GetString("TodayMood", "");
        if (!string.IsNullOrEmpty(today))
        {
            for (int i = 0; i < _keys.Length; i++)
            {
                if (_keys[i] == today)
                {
                    ApplyVisual(i);
                    break;
                }
            }
        }
    }

    private void Select(int index)
    {
        if (_keys == null || index < 0 || index >= _keys.Length) return;
        ApplyVisual(index);
        PlayerPrefs.SetString("TodayMood", _keys[index]);
        PlayerPrefs.Save();
        if (_selectedLabel != null)
            _selectedLabel.text = "已選：" + (_labels != null && index < _labels.Length ? _labels[index] : _keys[index]);
        StartCoroutine(CloseSoon());
    }

    private System.Collections.IEnumerator CloseSoon()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        Close();
    }

    private void ApplyVisual(int index)
    {
        _selected = index;
        if (_images == null) return;
        for (int i = 0; i < _images.Length; i++)
        {
            if (_images[i] == null) continue;
            bool selected = i == index;
            _images[i].color = selected ? Color.white : _baseColors[i];
            var tmp = _images[i].GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
                tmp.color = selected || i == 0 || i == 1 ? IrisSoftUI.Ink : Color.white;
        }
    }

    private void Close()
    {
        if (_panel != null)
            UITransition.Ensure().HidePanel(_panel);
    }
}
