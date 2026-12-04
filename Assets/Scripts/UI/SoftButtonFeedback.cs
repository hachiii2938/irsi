using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Soft press scale feedback for uGUI buttons.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class SoftButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float duration = 0.12f;

    private Vector3 _baseScale = Vector3.one;
    private Coroutine _routine;
    private Button _button;

    private void Awake()
    {
        _baseScale = transform.localScale;
        if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
        _button = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_button != null && !_button.interactable) return;
        AnimateTo(_baseScale * pressedScale);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateTo(_baseScale);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        AnimateTo(_baseScale);
    }

    private void AnimateTo(Vector3 target)
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(ScaleRoutine(target));
    }

    private IEnumerator ScaleRoutine(Vector3 target)
    {
        Vector3 from = transform.localScale;
        float t = 0f;
        float d = Mathf.Max(0.01f, duration);
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            float p = UITween.EaseOutCubic(Mathf.Clamp01(t / d));
            transform.localScale = Vector3.LerpUnclamped(from, target, p);
            yield return null;
        }
        transform.localScale = target;
        _routine = null;
    }

    public static void AttachTo(Button button)
    {
        if (button == null) return;
        if (button.GetComponent<SoftButtonFeedback>() == null)
            button.gameObject.AddComponent<SoftButtonFeedback>();
    }

    public static void AttachAllUnder(Transform root)
    {
        if (root == null) return;
        var buttons = root.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
            AttachTo(buttons[i]);
    }
}
