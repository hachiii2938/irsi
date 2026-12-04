using UnityEngine;

/// <summary>
/// 主島控制器：管理活動區域入口、場景切換
/// </summary>
public class MainIslandController : MonoBehaviour
{
    [SerializeField] private string activityAreaTriggerTag = "ActivityEntrance";
    [SerializeField] private GameObject player;

    private void OnTriggerEnter(Collider other)
    {
        // 腳本可掛在「入口 Trigger」上（other = 玩家）或「玩家」上（other = 入口碰撞體）；兩種都要能載入場景。
        bool entranceReceivedPlayer = other.CompareTag("Player");
        bool playerEnteredZone = other.CompareTag(activityAreaTriggerTag)
            || other.gameObject.name.IndexOf("ActivityEntrance", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (entranceReceivedPlayer || playerEnteredZone)
            UITransition.GoToScene(SceneNames.ActivityArea);
    }
}
