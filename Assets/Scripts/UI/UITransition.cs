using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Soft full-screen fades for scene loads and panel open/close.
/// </summary>
public class UITransition : MonoBehaviour
{
    public static UITransition Instance { get; private set; }

    [SerializeField] private float defaultSceneFade = 0.35f;
    [SerializeField] private float defaultPanelFade = 0.22f;

    private CanvasGroup _overlay;
    private bool _busy;

    public bool IsBusy => _busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        Ensure();
    }

    public static UITransition Ensure()
    {
        if (Instance != null) return Instance;

        var existing = FindObjectOfType<UITransition>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }

        var go = new GameObject("UITransition");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<UITransition>();
        Instance.BuildOverlay();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (_overlay == null) BuildOverlay();
    }

    private void BuildOverlay()
    {
        var canvasGo = new GameObject("TransitionCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.AddComponent<GraphicRaycaster>();

        var fadeGo = new GameObject("Fade");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        var rect = fadeGo.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var img = fadeGo.AddComponent<Image>();
        img.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        img.raycastTarget = true;

        _overlay = fadeGo.AddComponent<CanvasGroup>();
        _overlay.alpha = 0f;
        _overlay.blocksRaycasts = false;
        _overlay.interactable = false;
    }

    public void LoadScene(string sceneName, float duration = -1f)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        if (_busy) return;
        Ensure();
        StartCoroutine(LoadSceneRoutine(sceneName, duration < 0f ? defaultSceneFade : duration));
    }

    public static void GoToScene(string sceneName, float duration = -1f)
    {
        Ensure().LoadScene(sceneName, duration);
    }

    private IEnumerator LoadSceneRoutine(string sceneName, float duration)
    {
        _busy = true;
        SetOverlayBlocking(true);
        yield return UITween.FadeCanvasGroup(_overlay, _overlay.alpha, 1f, duration * 0.55f);

        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone) yield return null;
        }
        else
        {
            SceneManager.LoadScene(sceneName);
            yield return null;
        }

        yield return null;
        yield return UITween.FadeCanvasGroup(_overlay, 1f, 0f, duration * 0.65f);
        SetOverlayBlocking(false);
        _busy = false;
    }

    public void ShowPanel(GameObject panel, float duration = -1f, Action onDone = null)
    {
        if (panel == null)
        {
            onDone?.Invoke();
            return;
        }

        float d = duration < 0f ? defaultPanelFade : duration;
        panel.SetActive(true);
        var cg = UITween.EnsureCanvasGroup(panel);
        cg.blocksRaycasts = true;
        cg.interactable = true;
        StopCoroutineOn(panel);
        StartCoroutine(UITween.FadeAndScale(panel, 0f, 1f, 0.94f, 1f, d, onDone));
    }

    public void HidePanel(GameObject panel, float duration = -1f, Action onDone = null)
    {
        if (panel == null)
        {
            onDone?.Invoke();
            return;
        }

        float d = duration < 0f ? defaultPanelFade : duration;
        var cg = UITween.EnsureCanvasGroup(panel);
        cg.interactable = false;
        StartCoroutine(HidePanelRoutine(panel, cg, d, onDone));
    }

    private IEnumerator HidePanelRoutine(GameObject panel, CanvasGroup cg, float duration, Action onDone)
    {
        yield return UITween.FadeAndScale(panel, cg != null ? cg.alpha : 1f, 0f, 1f, 0.96f, duration);
        if (panel != null) panel.SetActive(false);
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
        }
        if (panel != null) panel.transform.localScale = Vector3.one;
        onDone?.Invoke();
    }

    private void StopCoroutineOn(GameObject panel)
    {
        // No per-panel runner; overlapping Show/Hide on same panel is rare for this flow.
    }

    private void SetOverlayBlocking(bool block)
    {
        if (_overlay == null) return;
        _overlay.blocksRaycasts = block;
        _overlay.interactable = block;
    }
}
