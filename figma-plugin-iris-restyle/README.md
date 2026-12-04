# IRIS Soft Restyle（本機 Figma Plugin）

因 Figma MCP Starter 方案呼叫額度已用盡，用這個本機 plugin 一次把 `IRIS Game UI` 的 01–13 畫面重做成：

- 柔邊／淡描邊（不再用厚白硬框）
- 漸變背景、漸變按鈕、柔光陰影
- 更鬆的比例與趣味漂浮色塊

## 怎麼跑

1. 打開 Figma Desktop，開啟 **IRIS Game UI**  
   https://www.figma.com/design/TerfaTeU8ZCT42Lb9H3Stj
2. 選單 **Plugins → Development → Import plugin from manifest…**
3. 選這個檔案：  
   `My project/figma-plugin-iris-restyle/manifest.json`
4. 再跑一次 **Plugins → Development → IRIS Soft Restyle**
5. 完成後到 `01 Onboarding`、`02 Island Social` 查看新畫面

會清空這兩頁上的舊 screen frames，再重建 01–13。`00 Style + Foundations` 不會動。
