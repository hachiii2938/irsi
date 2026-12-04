using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Core Breath / Aura system: depletion, grayscale UI feedback, move slowdown, deep breath restore.
/// Grayscale uses a fullscreen UI Image (works without converting the project to URP).
/// </summary>
public class AuraManager : MonoBehaviour
{
    public static AuraManager Instance { get; private set; }

    [Header("Aura")]
    [SerializeField] private float aura = 100f;
    [SerializeField] private float maxAura = 100f;
    [SerializeField] private float lowAuraThreshold = 40f;
    [SerializeField] private float minSpeedMultiplier = 0.55f;

    [Header("Visual feedback")]
    [SerializeField] private Image grayscaleOverlay;
    [SerializeField] private float maxGrayscaleAlpha = 0.55f;
    [SerializeField] private float postBlendSpeed = 2f;

    [Header("Deep Breath")]
    [SerializeField] private float deepBreathDuration = 4f;
    [SerializeField] private AudioSource asmrAudio;
    [SerializeField] private AudioSource ambientAudio;
    [SerializeField] private float asmrTargetVolume = 0.8f;

    [Header("Refs")]
    [SerializeField] private PlayerMovement playerMovement;

    public event Action<float> OnAuraChanged;
    public event Action<float> OnBreathProgress;
    public event Action<bool> OnSafeZoneChanged;
    public event Action<bool> OnDeepBreathPrompt;

    public float Aura => aura;
    public float MaxAura => maxAura;
    public float AuraNormalized => maxAura <= 0f ? 0f : aura / maxAura;
    public bool InSafeZone { get; private set; }

    private float _overlayAlpha;
    private Coroutine _breathRoutine;
    private bool _breathing;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureGrayscaleOverlay();
        if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovement>();
        ApplyAuraSideEffects();
    }

    private void Update()
    {
        if (playerMovement == null) playerMovement = FindObjectOfType<PlayerMovement>();

        bool holdBreath = InSafeZone && (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0));
        if (holdBreath && !_breathing && aura < maxAura - 0.1f)
            StartDeepBreath();
        if (!holdBreath && _breathing)
            StopDeepBreath();

        UpdateGrayscaleOverlay();
    }

    private void EnsureGrayscaleOverlay()
    {
        if (grayscaleOverlay != null) return;
        var canvasGo = new GameObject("AuraGrayscaleCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        var imgGo = new GameObject("GrayscaleOverlay");
        imgGo.transform.SetParent(canvasGo.transform, false);
        var rect = imgGo.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        grayscaleOverlay = imgGo.AddComponent<Image>();
        grayscaleOverlay.color = new Color(0.35f, 0.35f, 0.38f, 0f);
        grayscaleOverlay.raycastTarget = false;
    }

    public void DepleteAura(float amount)
    {
        if (amount <= 0f) return;
        SetAura(aura - amount);
    }

    public void RestoreAura(float amount)
    {
        if (amount <= 0f) return;
        SetAura(aura + amount);
    }

    public bool TryConsumeAura(float amount)
    {
        if (amount <= 0f) return true;
        if (aura < amount) return false;
        SetAura(aura - amount);
        return true;
    }

    public void SetAura(float value)
    {
        aura = Mathf.Clamp(value, 0f, maxAura);
        ApplyAuraSideEffects();
        OnAuraChanged?.Invoke(aura);
    }

    public void SetSafeZone(bool safe)
    {
        if (InSafeZone == safe) return;
        InSafeZone = safe;
        OnSafeZoneChanged?.Invoke(safe);
        OnDeepBreathPrompt?.Invoke(safe);
    }

    public void StartDeepBreath()
    {
        if (_breathRoutine != null) StopCoroutine(_breathRoutine);
        _breathRoutine = StartCoroutine(DeepBreathRoutine());
    }

    private void StopDeepBreath()
    {
        _breathing = false;
        if (_breathRoutine != null)
        {
            StopCoroutine(_breathRoutine);
            _breathRoutine = null;
        }
        OnBreathProgress?.Invoke(0f);
        CrossfadeAudio(false);
    }

    private IEnumerator DeepBreathRoutine()
    {
        _breathing = true;
        CrossfadeAudio(true);
        float start = aura;
        float t = 0f;
        while (t < deepBreathDuration)
        {
            if (!InSafeZone || !(Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0)))
            {
                StopDeepBreath();
                yield break;
            }
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / deepBreathDuration);
            SetAura(Mathf.Lerp(start, maxAura, p));
            OnBreathProgress?.Invoke(p);
            yield return null;
        }
        SetAura(maxAura);
        OnBreathProgress?.Invoke(1f);
        _breathing = false;
        _breathRoutine = null;
        CrossfadeAudio(false);
    }

    private void CrossfadeAudio(bool toAsmr)
    {
        if (asmrAudio != null)
        {
            if (toAsmr && !asmrAudio.isPlaying) asmrAudio.Play();
            StartCoroutine(FadeVolume(asmrAudio, toAsmr ? asmrTargetVolume : 0f, 0.8f));
        }
        if (ambientAudio != null)
            StartCoroutine(FadeVolume(ambientAudio, toAsmr ? 0.15f : 0.7f, 0.8f));
    }

    private static IEnumerator FadeVolume(AudioSource src, float target, float duration)
    {
        if (src == null) yield break;
        float start = src.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            src.volume = Mathf.Lerp(start, target, t / duration);
            yield return null;
        }
        src.volume = target;
        if (target <= 0.01f && src.isPlaying) src.Stop();
    }

    private void ApplyAuraSideEffects()
    {
        float n = AuraNormalized;
        if (playerMovement != null)
            playerMovement.SpeedMultiplier = Mathf.Lerp(minSpeedMultiplier, 1f, n);
    }

    private void UpdateGrayscaleOverlay()
    {
        if (grayscaleOverlay == null) return;
        float target = 0f;
        if (aura < lowAuraThreshold)
            target = (1f - Mathf.Clamp01(aura / Mathf.Max(0.01f, lowAuraThreshold))) * maxGrayscaleAlpha;
        _overlayAlpha = Mathf.MoveTowards(_overlayAlpha, target, postBlendSpeed * Time.deltaTime);
        var c = grayscaleOverlay.color;
        c.a = _overlayAlpha;
        grayscaleOverlay.color = c;
    }
}
