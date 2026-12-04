using UnityEngine;

public enum GazeZoneKind
{
    Stress,
    Safe
}

/// <summary>
/// City stress drains Aura outdoors; Safe zones enable deep breath + calming audio.
/// </summary>
[RequireComponent(typeof(Collider))]
public class GazeZone : MonoBehaviour
{
    [SerializeField] private GazeZoneKind kind = GazeZoneKind.Stress;
    [SerializeField] private float depletePerSecond = 6f;
    [SerializeField] private AudioSource cityNoise;
    [SerializeField] private AudioSource calmAsmr;
    [SerializeField] private GameObject deepBreathPromptUi;

    private int _playersInside;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playersInside++;
        if (_playersInside == 1) EnterZone();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playersInside = Mathf.Max(0, _playersInside - 1);
        if (_playersInside == 0) ExitZone();
    }

    private void OnTriggerStay(Collider other)
    {
        if (kind != GazeZoneKind.Stress) return;
        if (!other.CompareTag("Player")) return;
        if (AuraManager.Instance != null)
            AuraManager.Instance.DepleteAura(depletePerSecond * Time.deltaTime);
    }

    private void EnterZone()
    {
        if (kind == GazeZoneKind.Stress)
        {
            if (cityNoise != null && !cityNoise.isPlaying) cityNoise.Play();
            if (calmAsmr != null) calmAsmr.volume = 0f;
        }
        else
        {
            if (cityNoise != null) cityNoise.Stop();
            if (calmAsmr != null)
            {
                if (!calmAsmr.isPlaying) calmAsmr.Play();
                calmAsmr.volume = 0.75f;
            }
            if (AuraManager.Instance != null) AuraManager.Instance.SetSafeZone(true);
            if (deepBreathPromptUi != null) deepBreathPromptUi.SetActive(true);
        }
    }

    private void ExitZone()
    {
        if (kind == GazeZoneKind.Safe)
        {
            if (AuraManager.Instance != null) AuraManager.Instance.SetSafeZone(false);
            if (deepBreathPromptUi != null) deepBreathPromptUi.SetActive(false);
            if (calmAsmr != null) calmAsmr.volume = 0f;
        }
    }
}
