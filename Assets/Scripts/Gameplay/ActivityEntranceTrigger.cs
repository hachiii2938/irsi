using UnityEngine;

/// <summary>
/// 活動區域入口：玩家進入 Trigger 時載入活動區域場景
/// </summary>
[RequireComponent(typeof(Collider))]
public class ActivityEntranceTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            UITransition.GoToScene(SceneNames.ActivityArea);
        }
    }
}
