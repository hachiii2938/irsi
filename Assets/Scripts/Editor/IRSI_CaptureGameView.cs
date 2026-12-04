using System.IO;
using UnityEditor;
using UnityEngine;

public static class IRSI_CaptureGameView
{
    [MenuItem("IRSI/Capture Game View Screenshot")]
    public static void Capture()
    {
        string dir = Path.Combine(Application.dataPath, "..", "Screenshots");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "soft_ui_verify.png");
        ScreenCapture.CaptureScreenshot(path);
        Debug.Log("[IRSI] Capturing Game view to " + path + " (wait 1 frame)");
        EditorApplication.delayCall += () =>
        {
            AssetDatabase.Refresh();
            Debug.Log("[IRSI] Game view screenshot requested: " + path);
        };
    }
}
