using System.Collections;
using UnityEngine;

/// <summary>
/// Intermittent "family passing in the corridor" one-shots.
/// Attach near the open doorway / corridor. Leave <see cref="passClips"/> empty until you drop audio files in;
/// empty array = silent (no errors).
/// Suggested: 3D AudioSource, Spatial Blend ≈ 1, place at doorway; volume 0.2–0.5.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class CorridorFamilyPassAudio : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [Tooltip("Footsteps / muffled talk / door-gap noise — assign later.")]
    [SerializeField] private AudioClip[] passClips;
    [SerializeField] private float minInterval = 8f;
    [SerializeField] private float maxInterval = 22f;
    [SerializeField] [Range(0f, 1f)] private float volume = 0.35f;
    [SerializeField] private bool playOnEnable = true;
    [Tooltip("When a pass clip actually plays, warn the sanctuary (family in corridor).")]
    [SerializeField] private FoldableSanctuary sanctuary;
    [SerializeField] private bool triggerGazeOnPass = true;

    private Coroutine _loop;

    private void Reset()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1.2f;
            audioSource.maxDistance = 12f;
        }
    }

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (playOnEnable)
            _loop = StartCoroutine(PassLoop());
    }

    private void OnDisable()
    {
        if (_loop != null)
        {
            StopCoroutine(_loop);
            _loop = null;
        }
    }

    private IEnumerator PassLoop()
    {
        // small initial delay so scene load is quiet
        yield return new WaitForSeconds(Random.Range(minInterval * 0.25f, minInterval));

        while (enabled)
        {
            TryPlayOne();
            float wait = Random.Range(Mathf.Max(0.5f, minInterval), Mathf.Max(minInterval, maxInterval));
            yield return new WaitForSeconds(wait);
        }
    }

    private void TryPlayOne()
    {
        if (audioSource == null || passClips == null || passClips.Length == 0)
            return;

        AudioClip clip = passClips[Random.Range(0, passClips.Length)];
        if (clip == null)
            return;

        audioSource.PlayOneShot(clip, volume);
        if (triggerGazeOnPass && sanctuary != null)
            sanctuary.TriggerExternalGaze();
    }

    public void SetSanctuary(FoldableSanctuary s) => sanctuary = s;

#if UNITY_EDITOR
    [ContextMenu("Debug Play One Shot")]
    private void DebugPlayOneShot()
    {
        TryPlayOne();
    }
#endif
}
