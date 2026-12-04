using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 留言板介面：顯示留言、新增留言（原型用 PlayerPrefs 儲存）
/// </summary>
public class MessageBoardUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private Transform messageListContent;
    [SerializeField] private GameObject messageItemPrefab;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject parentPanelToClose;

    private const string MessagesKey = "Messages";
    /// <summary>JsonUtility 需要物件根節點，不可使用頂層 "[]"。</summary>
    private const string EmptyMessagesJson = "{\"messages\":[]}";

    private List<string> _messages = new List<string>();

    private void Start()
    {
        AutoFind();
        LoadMessages();
        RefreshMessageList();

        if (sendButton != null)
        {
            sendButton.onClick.RemoveAllListeners();
            sendButton.onClick.AddListener(OnSend);
        }
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBack);
        }

        SoftButtonFeedback.AttachTo(sendButton);
        SoftButtonFeedback.AttachTo(backButton);
    }

    private void AutoFind()
    {
        if (inputField == null)
        {
            var t = transform.Find("Input") ?? transform.Find("InputField");
            if (t != null) inputField = t.GetComponent<TMP_InputField>();
            if (inputField == null) inputField = GetComponentInChildren<TMP_InputField>(true);
        }
        if (sendButton == null)
        {
            var t = transform.Find("SendButton") ?? GameObject.Find("SendButton")?.transform;
            if (t != null) sendButton = t.GetComponent<Button>();
        }
        if (backButton == null)
        {
            var t = transform.Find("BackButton") ?? GameObject.Find("MsgBackBtn")?.transform;
            if (t != null) backButton = t.GetComponent<Button>();
        }
        if (messageListContent == null)
        {
            var t = transform.Find("MessageList/Viewport/Content")
                    ?? transform.Find("Scroll View/Viewport/Content")
                    ?? transform.Find("Content");
            if (t != null) messageListContent = t;
        }
    }

    private void LoadMessages()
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

    private void SaveMessages()
    {
        var wrapper = new MessageList { messages = _messages };
        PlayerPrefs.SetString(MessagesKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    [System.Serializable]
    private class MessageList
    {
        public List<string> messages;
    }

    private void OnSend()
    {
        string text = inputField != null ? inputField.text.Trim() : "";
        if (string.IsNullOrEmpty(text)) return;

        _messages.Add(text);
        SaveMessages();
        if (inputField != null) inputField.text = "";
        RefreshMessageList();
    }

    private void RefreshMessageList()
    {
        if (messageListContent == null) return;

        foreach (Transform child in messageListContent)
            Destroy(child.gameObject);

        if (messageItemPrefab != null)
        {
            foreach (var msg in _messages)
            {
                var item = Instantiate(messageItemPrefab, messageListContent);
                var tmp = item.GetComponentInChildren<TextMeshProUGUI>();
                if (tmp != null) tmp.text = msg;
            }
            return;
        }

        // Fallback when no prefab is wired: spawn simple TMP rows.
        foreach (var msg in _messages)
        {
            var item = new GameObject("MessageItem");
            item.transform.SetParent(messageListContent, false);
            var le = item.AddComponent<LayoutElement>();
            le.preferredHeight = 32;
            le.flexibleWidth = 1;
            var tmp = item.AddComponent<TextMeshProUGUI>();
            tmp.text = msg;
            tmp.fontSize = 16;
            tmp.color = new Color(0.16f, 0.23f, 0.28f);
            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) tmp.font = font;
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
