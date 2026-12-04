using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 測試主畫面：直接進入主島，供團隊驗證流程
/// </summary>
public class TestMainMenuController : MonoBehaviour
{
    [SerializeField] private Button enterIslandButton;
    [SerializeField] private Button resetProgressButton;

    private void Start()
    {
        if (enterIslandButton != null)
        {
            enterIslandButton.onClick.AddListener(OnEnterIsland);
            SoftButtonFeedback.AttachTo(enterIslandButton);
        }
        if (resetProgressButton != null)
        {
            resetProgressButton.onClick.AddListener(OnResetProgress);
            SoftButtonFeedback.AttachTo(resetProgressButton);
        }
    }

    private void OnEnterIsland()
    {
        UITransition.GoToScene(SceneNames.MainIsland);
    }

    private void OnResetProgress()
    {
        PlayerData.ResetProgress();
    }
}
