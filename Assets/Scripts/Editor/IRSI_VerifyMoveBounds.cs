using UnityEditor;
using UnityEngine;

/// <summary>
/// Play-mode checks for camera-relative movement, edge barriers, and fall recovery.
/// Menu: IRSI > Verify Move And Bounds
/// </summary>
public static class IRSI_VerifyMoveBounds
{
    [MenuItem("IRSI/Verify Move And Bounds")]
    public static void Run()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Enter Play mode first.");
            return;
        }

        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null) { Debug.LogError("[IRSI] No Player."); return; }
        var cc = player.GetComponent<CharacterController>();
        var pm = player.GetComponent<PlayerMovement>();
        var cam = Camera.main;
        if (cc == null || cam == null) { Debug.LogError("[IRSI] Missing CC or camera."); return; }

        Vector3 camFwd = cam.transform.forward; camFwd.y = 0f; camFwd.Normalize();
        Vector3 camRight = cam.transform.right; camRight.y = 0f; camRight.Normalize();
        Debug.Log($"[IRSI] Cam-relative axes: forward={camFwd} right={camRight} " +
                  $"(W=forward, A=-right). yaw={cam.transform.eulerAngles.y:F0}");

        // Confirm edge barriers exist (4 walls for the box).
        var barrier = GameObject.Find("EdgeBarrier_MainIsland");
        int walls = barrier != null ? barrier.transform.childCount : 0;
        Debug.Log($"[IRSI] EdgeBarrier_MainIsland children={walls} (expect 4)");

        // Start near the east lip so a short dash must hit Wall_E.
        if (pm != null) pm.enabled = false;
        var start = new Vector3(30f, -0.9f, -2.7f);
        cc.enabled = false;
        player.transform.position = start;
        cc.enabled = true;

        var existing = player.GetComponent<IRSI_BoundsTestDriver>();
        if (existing != null) Object.Destroy(existing);
        var driver = player.AddComponent<IRSI_BoundsTestDriver>();
        driver.Init(start, Vector3.right, 12f, 2f, pm);
    }
}
