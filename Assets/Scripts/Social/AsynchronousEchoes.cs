using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Non-toxic floating bottle: send message, read-only reply with lamp / flower actions.
/// </summary>
public class AsynchronousEchoes : MonoBehaviour
{
    [SerializeField] private GameObject bottlePrefab;
    [SerializeField] private Transform waterSpawn;
    [SerializeField] private float auraRestoreOnSend = 5f;
    [SerializeField] private TMP_InputField composeInput;
    [SerializeField] private Button sendButton;

    [Header("Read UI")]
    [SerializeField] private GameObject messagePopup;
    [SerializeField] private TMP_Text messageLabel;
    [SerializeField] private Button lampButton;
    [SerializeField] private Button flowerButton;
    [SerializeField] private Button closeButton;

    [Header("VFX")]
    [SerializeField] private ParticleSystem warmLampStars;
    [SerializeField] private GameObject flowerPrefab;
    [SerializeField] private Transform flowerSpawn;

    public UnityEvent OnLampLit;
    public UnityEvent OnFlowerPlanted;

    private GameObject _currentBottle;

    private void Start()
    {
        if (messagePopup != null) messagePopup.SetActive(false);
        if (sendButton != null) sendButton.onClick.AddListener(() =>
        {
            var text = composeInput != null ? composeInput.text : "";
            SendBottle(text);
        });
        if (lampButton != null) lampButton.onClick.AddListener(OnLightWarmLamp);
        if (flowerButton != null) flowerButton.onClick.AddListener(OnPlantFlower);
        if (closeButton != null) closeButton.onClick.AddListener(() =>
        {
            if (messagePopup != null) messagePopup.SetActive(false);
        });
    }

    public void SendBottle(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var pos = waterSpawn != null ? waterSpawn.position : transform.position + Vector3.forward * 2f;
        GameObject bottle;
        if (bottlePrefab != null)
            bottle = Instantiate(bottlePrefab, pos, Quaternion.identity);
        else
        {
            bottle = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bottle.name = "MessageBottle";
            bottle.transform.position = pos;
            bottle.transform.localScale = new Vector3(0.3f, 0.4f, 0.3f);
        }

        var data = bottle.GetComponent<BottleMessage>();
        if (data == null) data = bottle.AddComponent<BottleMessage>();
        data.message = message.Trim();

        if (AuraManager.Instance != null)
            AuraManager.Instance.RestoreAura(auraRestoreOnSend);

        if (composeInput != null) composeInput.text = "";
    }

    public void InteractWithBottle(GameObject bottle)
    {
        if (bottle == null) return;
        _currentBottle = bottle;
        var data = bottle.GetComponent<BottleMessage>();
        if (messageLabel != null)
            messageLabel.text = data != null ? data.message : "";
        if (messagePopup != null) messagePopup.SetActive(true);
    }

    private void OnLightWarmLamp()
    {
        if (warmLampStars != null) warmLampStars.Play();
        else
        {
            var go = new GameObject("WarmLampStars");
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.85f, 0.4f);
            main.startSpeed = 2f;
            main.startLifetime = 3f;
            go.transform.position = Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 2f : Vector3.up * 2f;
            ps.Play();
            Destroy(go, 4f);
        }
        OnLampLit?.Invoke();
    }

    private void OnPlantFlower()
    {
        var pos = flowerSpawn != null ? flowerSpawn.position : transform.position + Vector3.right * 1.5f;
        if (flowerPrefab != null)
            Instantiate(flowerPrefab, pos, Quaternion.identity);
        else
        {
            var flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flower.name = "ShoreFlower";
            flower.transform.position = pos;
            flower.transform.localScale = new Vector3(0.4f, 0.25f, 0.4f);
            var r = flower.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.95f, 0.45f, 0.7f);
        }
        OnFlowerPlanted?.Invoke();
    }
}

public class BottleMessage : MonoBehaviour
{
    public string message;
}

/// <summary>Optional: press E near bottle to open read UI.</summary>
public class BottleInteractable : MonoBehaviour
{
    [SerializeField] private AsynchronousEchoes echoes;
    [SerializeField] private float distance = 2.5f;
    [SerializeField] private KeyCode key = KeyCode.E;

    private void Update()
    {
        if (!Input.GetKeyDown(key)) return;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        if (Vector3.Distance(player.transform.position, transform.position) > distance) return;
        if (echoes == null) echoes = FindObjectOfType<AsynchronousEchoes>();
        if (echoes != null) echoes.InteractWithBottle(gameObject);
    }
}
