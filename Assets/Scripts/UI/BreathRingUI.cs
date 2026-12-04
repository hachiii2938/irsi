using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Expanding glow ring driven by AuraManager.OnBreathProgress.
/// </summary>
public class BreathRingUI : MonoBehaviour
{
    [SerializeField] private RectTransform ring;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float minScale = 0.4f;
    [SerializeField] private float maxScale = 1.6f;

    private void OnEnable()
    {
        if (AuraManager.Instance != null)
            AuraManager.Instance.OnBreathProgress += OnProgress;
        SetVisible(0f);
    }

    private void OnDisable()
    {
        if (AuraManager.Instance != null)
            AuraManager.Instance.OnBreathProgress -= OnProgress;
    }

    private void Start()
    {
        if (AuraManager.Instance != null)
        {
            AuraManager.Instance.OnBreathProgress -= OnProgress;
            AuraManager.Instance.OnBreathProgress += OnProgress;
        }
        if (ring == null) ring = transform as RectTransform;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnProgress(float p)
    {
        SetVisible(p);
        if (ring != null)
        {
            float s = Mathf.Lerp(minScale, maxScale, p);
            ring.localScale = Vector3.one * s;
        }
    }

    private void SetVisible(float p)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = p <= 0.01f ? 0f : Mathf.Clamp01(0.2f + p);
        else if (ring != null)
            ring.gameObject.SetActive(p > 0.01f);
    }
}
