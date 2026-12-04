using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Always-on Aura bar + deep breath prompt visibility.
/// </summary>
public class AuraHUDController : MonoBehaviour
{
    [SerializeField] private Slider auraSlider;
    [SerializeField] private TMP_Text auraLabel;
    [SerializeField] private GameObject deepBreathPrompt;

    private void OnEnable()
    {
        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.OnAuraChanged += OnAura;
            AuraManager.Instance.OnDeepBreathPrompt += OnPrompt;
            OnAura(AuraManager.Instance.Aura);
        }
    }

    private void OnDisable()
    {
        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.OnAuraChanged -= OnAura;
            AuraManager.Instance.OnDeepBreathPrompt -= OnPrompt;
        }
    }

    private void Start()
    {
        if (AuraManager.Instance == null)
        {
            var go = new GameObject("AuraManager");
            go.AddComponent<AuraManager>();
        }
        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.OnAuraChanged -= OnAura;
            AuraManager.Instance.OnAuraChanged += OnAura;
            AuraManager.Instance.OnDeepBreathPrompt -= OnPrompt;
            AuraManager.Instance.OnDeepBreathPrompt += OnPrompt;
            OnAura(AuraManager.Instance.Aura);
        }
        if (deepBreathPrompt != null) deepBreathPrompt.SetActive(false);
    }

    private void OnAura(float value)
    {
        if (AuraManager.Instance == null) return;
        if (auraSlider != null)
        {
            auraSlider.maxValue = AuraManager.Instance.MaxAura;
            auraSlider.value = value;
        }
        if (auraLabel != null)
            auraLabel.text = $"Aura {Mathf.RoundToInt(value)}";
    }

    private void OnPrompt(bool show)
    {
        if (deepBreathPrompt != null) deepBreathPrompt.SetActive(show);
    }
}
