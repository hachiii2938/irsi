using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Runtime binder for soft-built share wall.
/// </summary>
public class MessageBoardBinder : MonoBehaviour
{
    private const string MessagesKey = "Messages";
    private const string EmptyMessagesJson = "{\"messages\":[]}";

    private TMP_InputField _input;
    private Button _send;
    private Transform _content;
    private Button _back;
    private GameObject _panel;
    private List<string> _messages = new List<string>();

    [System.Serializable]
    private class MessageList
    {
        public List<string> messages;
    }

    public void Bind(TMP_InputField input, Button send, Transform content, Button back, GameObject panel)
    {
        _input = input;
        _send = send;
        _content = content;
        _back = back;
        _panel = panel;

        Load();
        Refresh();

        if (_send != null)
        {
            _send.onClick.RemoveAllListeners();
            _send.onClick.AddListener(OnSend);
            SoftButtonFeedback.AttachTo(_send);
        }
        if (_back != null)
        {
            _back.onClick.RemoveAllListeners();
            _back.onClick.AddListener(Close);
            SoftButtonFeedback.AttachTo(_back);
        }
    }

    private void Load()
    {
        string json = PlayerPrefs.GetString(MessagesKey, EmptyMessagesJson);
        try
        {
            _messages = JsonUtility.FromJson<MessageList>(json)?.messages ?? new List<string>();
        }
        catch
        {
            _messages = new List<string>();
        }
    }

    private void Save()
    {
        PlayerPrefs.SetString(MessagesKey, JsonUtility.ToJson(new MessageList { messages = _messages }));
        PlayerPrefs.Save();
    }

    private void OnSend()
    {
        string text = _input != null ? _input.text.Trim() : "";
        if (string.IsNullOrEmpty(text)) return;
        _messages.Add(text);
        Save();
        if (_input != null) _input.text = "";
        Refresh();
    }

    private void Refresh()
    {
        if (_content == null) return;
        foreach (Transform child in _content)
            Destroy(child.gameObject);

        foreach (var msg in _messages)
        {
            var item = new GameObject("MessageItem");
            item.transform.SetParent(_content, false);
            item.AddComponent<LayoutElement>().preferredHeight = 56;
            var img = item.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.72f);
            var tmp = IrisSoftUI.Label(item.transform, "Text", msg, 16f, IrisSoftUI.Ink, TextAlignmentOptions.Left);
            tmp.fontStyle = FontStyles.Normal;
            var tr = tmp.rectTransform;
            IrisSoftUI.Stretch(tr);
            tr.offsetMin = new Vector2(16, 8);
            tr.offsetMax = new Vector2(-16, -8);
        }
    }

    private void Close()
    {
        if (_panel != null)
            UITransition.Ensure().HidePanel(_panel);
    }
}
