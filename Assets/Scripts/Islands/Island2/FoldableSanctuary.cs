using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SanctuaryMode
{
    RealMode,
    DisguiseMode
}

/// <summary>
/// Home privacy: Real vs Disguise props, 3s fold ritual, upgrade to permanent RealMode.
/// </summary>
public class FoldableSanctuary : MonoBehaviour
{
    [SerializeField] private SanctuaryMode mode = SanctuaryMode.RealMode;
    [SerializeField] private List<GameObject> realProps = new List<GameObject>();
    [SerializeField] private List<GameObject> plainProps = new List<GameObject>();
    [SerializeField] private GameObject protectiveShield;
    [SerializeField] private GameObject gazeWarningUi;
    [SerializeField] private KeyCode foldKey = KeyCode.F;
    [SerializeField] private float foldDuration = 3f;
    [SerializeField] private int sanctuaryLevel;
    [SerializeField] private float auraCostPerLevel = 25f;
    [Tooltip("Optional Blender desk hinge controller (DeskFold).")]
    [SerializeField] private DeskFoldController deskFold;

    private bool _gazeActive;
    private bool _folding;
    private bool _permanentReal;

    public int SanctuaryLevel => sanctuaryLevel;
    public SanctuaryMode Mode => mode;

    private void Start()
    {
        if (sanctuaryLevel >= 3) ApplyMaxLevel();
        else ApplyModeVisuals(false);
        if (protectiveShield != null) protectiveShield.SetActive(_permanentReal);
        if (gazeWarningUi != null) gazeWarningUi.SetActive(false);
    }

    private void Update()
    {
        if (_permanentReal || _folding) return;
        if (_gazeActive && Input.GetKeyDown(foldKey))
            StartCoroutine(FoldRitual());
    }

    /// <summary>Call from footsteps / warning signal.</summary>
    public void TriggerExternalGaze()
    {
        if (_permanentReal) return;
        _gazeActive = true;
        if (gazeWarningUi != null) gazeWarningUi.SetActive(true);
    }

    public void ClearExternalGaze()
    {
        _gazeActive = false;
        if (gazeWarningUi != null) gazeWarningUi.SetActive(false);
    }

    public bool LevelUpSanctuary()
    {
        if (sanctuaryLevel >= 3) return false;
        if (AuraManager.Instance != null && !AuraManager.Instance.TryConsumeAura(auraCostPerLevel))
            return false;
        sanctuaryLevel++;
        if (sanctuaryLevel >= 3) ApplyMaxLevel();
        return true;
    }

    private void ApplyMaxLevel()
    {
        sanctuaryLevel = 3;
        _permanentReal = true;
        mode = SanctuaryMode.RealMode;
        ApplyModeVisuals(false);
        if (protectiveShield != null) protectiveShield.SetActive(true);
        ClearExternalGaze();
    }

    private IEnumerator FoldRitual()
    {
        _folding = true;
        if (deskFold != null)
            deskFold.PlayClose();

        float t = 0f;
        var startScales = new List<Vector3>();
        foreach (var p in realProps)
            startScales.Add(p != null ? p.transform.localScale : Vector3.one);

        while (t < foldDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / foldDuration);
            for (int i = 0; i < realProps.Count; i++)
            {
                if (realProps[i] == null) continue;
                // Skip desk flap/hinge pieces — hinge anim handles them
                if (deskFold != null && IsUnderDeskFold(realProps[i].transform))
                    continue;
                realProps[i].transform.localScale = Vector3.Lerp(startScales[i], Vector3.zero, u);
            }
            yield return null;
        }

        mode = SanctuaryMode.DisguiseMode;
        ApplyModeVisuals(true);
        _folding = false;
        ClearExternalGaze();
    }

    private void ApplyModeVisuals(bool resetRealScale)
    {
        bool real = mode == SanctuaryMode.RealMode;
        if (deskFold != null)
        {
            if (real) deskFold.PlayOpen();
            else deskFold.PlayClose();
        }

        foreach (var p in realProps)
        {
            if (p == null) continue;
            if (deskFold != null && IsUnderDeskFold(p.transform))
            {
                p.SetActive(true);
                continue;
            }
            p.SetActive(real);
            if (real && resetRealScale) p.transform.localScale = Vector3.one;
            else if (real) p.transform.localScale = Vector3.one;
        }
        foreach (var p in plainProps)
        {
            if (p != null) p.SetActive(!real);
        }
    }

    private bool IsUnderDeskFold(Transform t)
    {
        if (deskFold == null || t == null) return false;
        return t == deskFold.transform || t.IsChildOf(deskFold.transform);
    }

    public void SetDeskFold(DeskFoldController controller) => deskFold = controller;
}
