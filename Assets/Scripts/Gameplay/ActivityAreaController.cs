using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 活動區域控制器：返回主島
/// </summary>
public class ActivityAreaController : MonoBehaviour
{
    [SerializeField] private Button returnButton;

    private void Start()
    {
        if (returnButton == null)
        {
            var go = GameObject.Find("ReturnButton");
            if (go != null) returnButton = go.GetComponent<Button>();
        }
        if (returnButton != null)
        {
            returnButton.onClick.RemoveAllListeners();
            returnButton.onClick.AddListener(ReturnToMainIsland);
            SoftButtonFeedback.AttachTo(returnButton);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            ReturnToMainIsland();
    }

    private void ReturnToMainIsland()
    {
        UITransition.GoToScene(SceneNames.MainIsland);
    }
}
