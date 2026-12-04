using UnityEngine;

/// <summary>
/// Matching frequency → glow fusion, harmonic audio, aura restore, SilentEscort → Queer Bus Sign.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ResonanceZone : MonoBehaviour
{
    [SerializeField] private LightFrequency zoneFrequency = LightFrequency.Jazz_528Hz;
    [SerializeField] private Light partnerLight;
    [SerializeField] private AudioSource harmonicAudio;
    [SerializeField] private float auraRestorePerSecond = 4f;
    [SerializeField] private float escortSeconds = 5f;
    [SerializeField] private GameObject queerBusSignPrefab;
    [SerializeField] private Transform busSignSpawn;
    [SerializeField] private GameObject busSignToastUi;

    private LightFrequencyController _playerFreq;
    private float _escortTimer;
    private bool _rewardGiven;
    private bool _resonating;
    private float _blend;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerFreq = other.GetComponent<LightFrequencyController>()
                      ?? other.GetComponentInParent<LightFrequencyController>();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerFreq = null;
        _resonating = false;
        _escortTimer = 0f;
        _blend = 0f;
        if (harmonicAudio != null) harmonicAudio.volume = 0f;
    }

    private void Update()
    {
        if (_playerFreq == null) return;
        bool match = LightFrequencyController.AreCompatible(_playerFreq.Frequency, zoneFrequency);
        _resonating = match;
        _blend = Mathf.MoveTowards(_blend, match ? 1f : 0f, Time.deltaTime * 1.5f);

        ApplyGlowFusion(_blend);

        if (harmonicAudio != null)
        {
            if (match && !harmonicAudio.isPlaying) harmonicAudio.Play();
            harmonicAudio.volume = Mathf.Lerp(0f, 0.7f, _blend);
        }

        if (!match)
        {
            _escortTimer = 0f;
            return;
        }

        if (AuraManager.Instance != null)
            AuraManager.Instance.RestoreAura(auraRestorePerSecond * Time.deltaTime);

        var move = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        if (move.sqrMagnitude > 0.05f)
            _escortTimer += Time.deltaTime;
        else
            _escortTimer = Mathf.Max(0f, _escortTimer - Time.deltaTime * 0.5f);

        if (!_rewardGiven && _escortTimer >= escortSeconds)
            GrantQueerBusSign();
    }

    private void ApplyGlowFusion(float t)
    {
        var playerLight = _playerFreq != null ? _playerFreq.AuraLight : null;
        if (playerLight != null)
        {
            playerLight.range = Mathf.Lerp(6f, 10f, t);
            playerLight.intensity = Mathf.Lerp(1.8f, 3.2f, t);
        }
        if (partnerLight != null)
        {
            partnerLight.range = Mathf.Lerp(4f, 9f, t);
            partnerLight.intensity = Mathf.Lerp(1.2f, 2.8f, t);
            if (playerLight != null)
                partnerLight.color = Color.Lerp(partnerLight.color, playerLight.color, t * 0.5f);
        }
    }

    private void GrantQueerBusSign()
    {
        _rewardGiven = true;
        if (queerBusSignPrefab != null)
        {
            var pos = busSignSpawn != null ? busSignSpawn.position : transform.position + Vector3.up * 1.2f;
            Instantiate(queerBusSignPrefab, pos, Quaternion.identity);
        }
        if (busSignToastUi != null) busSignToastUi.SetActive(true);
        PlayerPrefs.SetInt("Unlocked_QueerBusSign", 1);
        PlayerPrefs.Save();
        Debug.Log("[IRSI] Unlocked Queer Bus Sign (香港酷兒小巴牌)");
    }
}
