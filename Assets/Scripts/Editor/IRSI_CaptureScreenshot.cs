using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Renders the active scene's main camera to a PNG for visual verification.
/// Menu: IRSI > Capture Scene Screenshot
/// </summary>
public static class IRSI_CaptureScreenshot
{
    private const string OutPath = "Screenshots/verify_main_island.png";

    [MenuItem("IRSI/Capture Scene Screenshot")]
    public static void Capture()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in Object.FindObjectsOfType<Camera>())
            {
                if (c.enabled && c.gameObject.activeInHierarchy) { cam = c; break; }
            }
        }
        if (cam == null)
        {
            Debug.LogError("[IRSI] No active camera found.");
            return;
        }
        RenderCam(cam, OutPath);
    }

    [MenuItem("IRSI/Capture Player Closeup")]
    public static void CapturePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("[IRSI] No Player in scene.");
            return;
        }

        // Log player state for verification.
        var anim = player.GetComponentInChildren<Animator>();
        var smrs = player.GetComponentsInChildren<SkinnedMeshRenderer>();
        Debug.Log($"[IRSI] Player pos={player.transform.position} anim={(anim ? anim.name + " avatar=" + (anim.avatar ? anim.avatar.name : "NULL") + " controller=" + (anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "NULL") : "NONE")} smrs={smrs.Length}");
        foreach (var smr in smrs)
        {
            Debug.Log($"[IRSI] SMR '{smr.name}' mesh={(smr.sharedMesh ? smr.sharedMesh.name : "NULL")} mats={smr.sharedMaterials.Length} bounds={smr.bounds}");
            foreach (var m in smr.sharedMaterials)
                Debug.Log($"[IRSI]   mat={(m ? m.name : "NULL")} shader={(m ? m.shader.name : "-")} mainTex={(m && m.mainTexture ? m.mainTexture.name : "none")}");
        }

        // Facing check: toes should point +Z in world when Player rotation is identity.
        var foot = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
        var toes = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftToes) : null;
        if (foot != null && toes != null)
        {
            var d = (toes.position - foot.position); d.y = 0f;
            Debug.Log($"[IRSI] Foot->Toe world dir = {d.normalized} (player rot {player.transform.rotation.eulerAngles})");
        }

        // Temp camera: 3/4 view from front-right, aimed at chest height.
        var go = new GameObject("__VerifyCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        var p = player.transform.position;
        go.transform.position = p + new Vector3(5f, 4f, 5f);
        go.transform.LookAt(p + Vector3.up * 2f);
        RenderCam(cam, "Screenshots/verify_player.png");
        Object.DestroyImmediate(go);
    }

    [MenuItem("IRSI/Capture View Toward Other Island")]
    public static void CaptureOtherIsland()
    {
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        var eye = player != null ? player.transform.position + Vector3.up * 3f : Vector3.zero;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        Vector3 target;
        string outPath;
        switch (scene)
        {
            case "Island2HomeExterior":
                target = new Vector3(1.44f, 5f, 0f); // MainIsland hub
                eye = new Vector3(61.3f, 52f, -24f); // platform north edge, above player's head
                outPath = "Screenshots/verify_island2_to_main.png";
                break;
            case "Island1SchoolExterior":
            case "Island3CityExterior":
                target = new Vector3(31f, 22f, -22f); // between MainIsland and Island2
                outPath = "Screenshots/verify_" + scene.ToLowerInvariant() + "_others.png";
                break;
            default: // MainIslandScene
                target = new Vector3(61.3f, 45f, -45f); // Island2 platform
                outPath = "Screenshots/verify_main_to_island2.png";
                break;
        }
        var go = new GameObject("__OtherIslandCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 2000f;
        go.transform.position = eye;
        go.transform.LookAt(target);
        RenderCam(cam, outPath);
        Object.DestroyImmediate(go);
    }

    [MenuItem("IRSI/Capture Diorama Wide (Orientation Check)")]
    public static void CaptureDioramaWide()
    {
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        var p = player != null ? player.transform.position : Vector3.zero;
        var go = new GameObject("__DioramaWideCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 32f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.85f, 0.82f, 0.76f);
        cam.farClipPlane = 500f;
        go.transform.position = p + new Vector3(10f, 14f, 10f);
        go.transform.LookAt(p + new Vector3(0f, 2f, 0f));
        RenderCam(cam, "Screenshots/verify_diorama_wide.png");
        Object.DestroyImmediate(go);
    }

    [MenuItem("IRSI/Log Key Positions")]
    public static void LogPositions()
    {
        foreach (var t in Object.FindObjectsOfType<Transform>())
        {
            var n = t.name;
            if (n.StartsWith("Portal_") || n.StartsWith("TailorShop") || n == "Player" ||
                n.Contains("Building") || n == "MainIsland" || n.Contains("Spawn"))
            {
                var r = t.GetComponent<Renderer>();
                string extra = r != null ? $" bounds={r.bounds}" : "";
                Debug.Log($"[IRSI] {Path(t)} pos={t.position}{extra}");
            }
        }
    }

    [MenuItem("IRSI/Debug Force Walk State")]
    public static void ForceWalk()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[IRSI] Enter Play mode first.");
            return;
        }
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null) return;
        var driver = player.GetComponent<PlayerAnimDriver>();
        if (driver != null) driver.enabled = false;
        var anim = player.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.SetFloat("Speed", 2f);
            Debug.Log("[IRSI] Forced Walk state (Speed=2, driver disabled)");
        }
    }

    [MenuItem("IRSI/Debug Log Anim State")]
    public static void LogAnimState()
    {
        if (!Application.isPlaying) { Debug.LogWarning("[IRSI] Enter Play mode first."); return; }
        var player = GameObject.FindGameObjectWithTag("Player") ?? GameObject.Find("Player");
        if (player == null) return;
        var anim = player.GetComponentInChildren<Animator>();
        if (anim == null) { Debug.Log("[IRSI] no animator"); return; }
        var st = anim.GetCurrentAnimatorStateInfo(0);
        Debug.Log($"[IRSI] state={(st.IsName("Walk") ? "Walk" : st.IsName("Idle") ? "Idle" : "?")} normTime={st.normalizedTime:F2} len={st.length:F2} Speed={anim.GetFloat("Speed"):F2} controller={(anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "NULL")} avatar={(anim.avatar ? anim.avatar.name : "NULL")}");
        var clip = anim.GetCurrentAnimatorClipInfo(0);
        foreach (var c in clip) Debug.Log("[IRSI]   playing clip: " + c.clip.name + " weight=" + c.weight);
    }

    [MenuItem("IRSI/Scan Missing Scripts")]
    public static void ScanMissingScripts()
    {
        int n = 0;
        foreach (var go in Object.FindObjectsOfType<GameObject>(true))
        {
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null)
                {
                    n++;
                    Debug.LogWarning("[IRSI] Missing script on: " + Path(go.transform) + " (scene: " + go.scene.name + ")");
                }
            }
        }
        Debug.Log("[IRSI] Missing script scan done. count=" + n);
    }

    [MenuItem("IRSI/Scan Broken Materials")]
    public static void ScanBroken()
    {
        int bad = 0;
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                bool broken = m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader";
                if (!broken) continue;
                bad++;
                Debug.LogWarning($"[IRSI] BROKEN mat on '{Path(r.transform)}' slot {i}: {(m == null ? "null" : m.name)}");
            }
        }
        Debug.Log($"[IRSI] Broken material scan done. bad={bad}");
    }

    private static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    private static void RenderCam(Camera cam, string outPath)
    {
        const int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rt.Release();

        Directory.CreateDirectory("Screenshots");
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log($"[IRSI] Screenshot saved: {outPath} (camera: {cam.name}, pos {cam.transform.position})");
    }
}
