# IRSI

IRSI 是一個 Unity 3D 原型。這個倉庫收錄可開啟的 Unity 專案、場景、程式、模型，以及 Blender 原始檔。

## 環境

- Unity **2022.3.62f3c1**（版本必須一致）
- 先安裝 [Git LFS](https://git-lfs.com/)，再 clone。房間模型與兩份 Blender 檔超過 GitHub 單檔 100 MB 上限，放在 LFS。

```bash
git lfs install
git clone <這個倉庫的網址>
```

用 Unity Hub 加入 clone 下來的資料夾，選 2022.3.62f3c1 打開。第一次開啟會重新匯入資源，`Library` 會在本機重建。

## 怎麼玩

1. 打開 `Assets/Scenes/MainMenuScene.unity`
2. 按 Play

Build Settings 已把 `MainMenuScene` 放在第一個場景。

| 步驟 | 場景 | 做什麼 |
|------|------|--------|
| 1 | Main Menu | 顯示 IRSI 標題 |
| 2 | 初次進入 | 顯示歡迎訊息，點標題進入角色設定 |
| 3 | Character Setup | 填個人資料，調整服裝，完成 |
| 4 | 回到 Main Menu | 按 Start Game 進入主島 |
| 5 | Main Island | WASD 移動，靠近佈告欄按 E 開選單 |
| 6 | Activity Area | 走進 ActivityEntrance |
| 7 | 佈告欄 | 角色設定 / 今日心情 / 留言板 |

主島操作：

- 移動：WASD 或方向鍵
- 佈告欄：靠近後按 **E**
- 活動區：走進 ActivityEntrance
- 返回：在活動區按「Return to Island」或 ESC

想跳過角色設定：打開 `Assets/Scenes/TestMainMenuScene.unity`，按 Enter Island。Reset Progress 會清掉本機進度。

編輯器選單 `IRSI > Setup All Scenes` 可重建場景；畫面是空的時用 `IRSI > Force Rebuild All Scenes`。

## 資料夾

- `Assets/Scenes`：選單、主島、三座島嶼外觀、五個室內場景
- `Assets/Scripts`：玩法、介面、場景流程
- `Assets/Art`：介面圖與角色
- `Assets/Models`：房間與場景模型。玩家家室內用的是 `Assets/Models/HKDeskRoom/HK_FoldingDesk_Room.glb`
- `Assets/Resources`：執行時載入的介面圖
- `BlenderScripts`：Blender 原始檔與匯入用模型
- `figma-plugin-iris-restyle`：介面樣式的 Figma 外掛
- `Screenshots`：遊戲畫面與碰撞檢查紀錄
- `Packages`、`ProjectSettings`：Unity 套件與專案設定
- `Assets/IRSI_README.md`：英文版操作說明

場景一覽：`MainMenuScene`、`TestMainMenuScene`、`CharacterSetupScene`、`MainIslandScene`、`ActivityAreaScene`、`Island1SchoolExterior`、`Island2HomeExterior`、`Island3CityExterior`、`Interior_AffirmationHall`、`Interior_QuietLounge`、`Interior_PlayerHome`、`Interior_SafePavilion`、`Interior_BottlePier`。

## 這個倉庫沒有放的檔案

- `Library`、`Logs`、`Temp`、`UserSettings`：Unity 在本機產生，打開專案會自己重建。
- `*.blend1`：Blender 自動備份，內容與 `.blend` 重複。
- `Assets/Resources/HKDeskRoom/HK_FoldingDesk_Room.fbx`：與房間模型重複，而且參照已損壞。室內場景用的是上面的 GLB。同資料夾的 FBX 後備檔在 `Assets/Models/HKDeskRoom/`。
- `STHeitiMedium.ttc`：macOS 系統字型，不在此公開散布。介面會改用系統的 STHeiti、黑體或蘋方。
