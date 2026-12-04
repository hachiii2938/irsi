using UnityEngine;
using TMPro;

/// <summary>
/// Thin wrapper so Bottle popup can be found / toggled from scene setup.
/// </summary>
public class BottleMessageUI : MonoBehaviour
{
    [SerializeField] private AsynchronousEchoes echoes;
    [SerializeField] private TMP_Text title;

    private void Awake()
    {
        if (title != null) title.text = "Floating Bottle";
        if (echoes == null) echoes = FindObjectOfType<AsynchronousEchoes>();
    }
}
