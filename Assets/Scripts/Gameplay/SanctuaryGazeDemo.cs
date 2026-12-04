using UnityEngine;

/// <summary>Demo: stepping into volume triggers sanctuary gaze warning.</summary>
public class SanctuaryGazeDemo : MonoBehaviour
{
    public FoldableSanctuary sanctuary;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && sanctuary != null)
            sanctuary.TriggerExternalGaze();
    }
}
