using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight UI tweens (fade / scale) without third-party libs.
/// </summary>
public static class UITween
{
    public static CanvasGroup EnsureCanvasGroup(GameObject go)
    {
        if (go == null) return null;
        var cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        return cg;
    }

    public static IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration, Action onDone = null)
    {
        if (cg == null)
        {
            onDone?.Invoke();
            yield break;
        }

        duration = Mathf.Max(0.01f, duration);
        cg.alpha = from;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float eased = EaseOutCubic(p);
            cg.alpha = Mathf.LerpUnclamped(from, to, eased);
            yield return null;
        }
        cg.alpha = to;
        onDone?.Invoke();
    }

    public static IEnumerator ScaleTransform(Transform target, Vector3 from, Vector3 to, float duration, Action onDone = null)
    {
        if (target == null)
        {
            onDone?.Invoke();
            yield break;
        }

        duration = Mathf.Max(0.01f, duration);
        target.localScale = from;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float eased = EaseOutCubic(p);
            target.localScale = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }
        target.localScale = to;
        onDone?.Invoke();
    }

    public static IEnumerator FadeAndScale(
        GameObject go,
        float alphaFrom,
        float alphaTo,
        float scaleFrom,
        float scaleTo,
        float duration,
        Action onDone = null)
    {
        if (go == null)
        {
            onDone?.Invoke();
            yield break;
        }

        var cg = EnsureCanvasGroup(go);
        var tr = go.transform;
        duration = Mathf.Max(0.01f, duration);
        cg.alpha = alphaFrom;
        tr.localScale = Vector3.one * scaleFrom;

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float eased = EaseOutCubic(p);
            cg.alpha = Mathf.LerpUnclamped(alphaFrom, alphaTo, eased);
            float s = Mathf.LerpUnclamped(scaleFrom, scaleTo, eased);
            tr.localScale = Vector3.one * s;
            yield return null;
        }

        cg.alpha = alphaTo;
        tr.localScale = Vector3.one * scaleTo;
        onDone?.Invoke();
    }

    public static float EaseOutCubic(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv;
    }

    public static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
