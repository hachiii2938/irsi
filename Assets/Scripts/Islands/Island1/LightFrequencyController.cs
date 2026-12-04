using UnityEngine;

public enum LightFrequency
{
    Rainfall_432Hz = 0,
    Jazz_528Hz = 1,
    Ocean_700Hz = 2
}

/// <summary>
/// Player aura glow light + selectable frequency (Island 1).
/// </summary>
public class LightFrequencyController : MonoBehaviour
{
    [SerializeField] private Light auraLight;
    [SerializeField] private LightFrequency frequency = LightFrequency.Jazz_528Hz;
    [SerializeField] private KeyCode cycleKey = KeyCode.Q;
    [SerializeField] private AudioSource frequencyAudio;
    [SerializeField] private AudioClip[] frequencyClips;

    [Header("Colors")]
    [SerializeField] private Color rainfallColor = new Color(0.45f, 0.7f, 1f);
    [SerializeField] private Color jazzColor = new Color(1f, 0.75f, 0.35f);
    [SerializeField] private Color oceanColor = new Color(0.35f, 0.95f, 0.85f);

    public LightFrequency Frequency => frequency;
    public Light AuraLight => auraLight;

    private void Awake()
    {
        if (auraLight == null)
        {
            var go = new GameObject("AuraGlow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            auraLight = go.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.range = 6f;
            auraLight.intensity = 1.8f;
        }
        ApplyFrequency();
    }

    private void Update()
    {
        if (Input.GetKeyDown(cycleKey))
        {
            frequency = (LightFrequency)(((int)frequency + 1) % 3);
            ApplyFrequency();
        }
    }

    public void SetFrequency(LightFrequency freq)
    {
        frequency = freq;
        ApplyFrequency();
    }

    private void ApplyFrequency()
    {
        if (auraLight == null) return;
        switch (frequency)
        {
            case LightFrequency.Rainfall_432Hz:
                auraLight.color = rainfallColor;
                auraLight.intensity = 1.6f;
                break;
            case LightFrequency.Jazz_528Hz:
                auraLight.color = jazzColor;
                auraLight.intensity = 2f;
                break;
            case LightFrequency.Ocean_700Hz:
                auraLight.color = oceanColor;
                auraLight.intensity = 1.8f;
                break;
        }

        if (frequencyAudio != null && frequencyClips != null && frequencyClips.Length > (int)frequency)
        {
            frequencyAudio.clip = frequencyClips[(int)frequency];
            if (frequencyAudio.clip != null) frequencyAudio.Play();
        }
    }

    public static bool AreCompatible(LightFrequency a, LightFrequency b)
    {
        if (a == b) return true;
        // Adjacent frequencies resonate softly
        return Mathf.Abs((int)a - (int)b) == 1;
    }
}
