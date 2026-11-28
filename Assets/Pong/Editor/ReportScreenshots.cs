using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Takes the Unity Editor screenshots used in the report (menu: Pong ANN / 3. Rapor Görüntülerini Al, or create
/// Temp/report_capture.request while the editor is open). Walks through the steps below, enters Play mode
/// where needed and saves the main editor window as PNG (PrintWindow). Inspector changes made here are
/// temporary: the scene is re-opened without saving at the end.
/// State survives the domain reload of entering Play mode through SessionState.
/// </summary>
[InitializeOnLoad]
public static class ReportScreenshots
{
    private const string RequestFile = "Temp/report_capture.request";
    private const string DoneFile = "Temp/report_capture.done";
    private const string OutDir = "docs/week10/images/editor";
    private const string StepKey = "PongShots.Step", TimeKey = "PongShots.T0", EnteredKey = "PongShots.Entered";

    // step: what to show                                          Play   wait (s)
    //  1 Pong scene, Brain settings in the Inspector               no     3
    //  2 Ball: MoveBall with Blip/Blop, collider, rigidbody        no     2
    //  3 red back wall: tag backwall, layer 9 backwall             no     3
    //  4 Play with the lecture settings (learning rate 0.11)       yes    25
    //  5 stop, turn the bounce raycast on (not saved)              no     2
    //  6 Play with the bounce raycast                              yes    25
    //  7 stop, re-open the scene without saving                    no     2
    private static readonly float[] Wait = { 0f, 3f, 3f, 3f, 45f, 2f, 45f, 2f };

    static ReportScreenshots()
    {
        EditorApplication.update += Tick;
    }

    [MenuItem("Pong ANN/3. Rapor Görüntülerini Al")]
    public static void Begin()
    {
        Directory.CreateDirectory(OutDir);
        if (File.Exists(DoneFile)) File.Delete(DoneFile);
        SessionState.SetInt(StepKey, 1);
        SessionState.SetBool(EnteredKey, false);
    }

    private static double Now => EditorApplication.timeSinceStartup;

    private static void Tick()
    {
        if (File.Exists(RequestFile))
        {
            File.Delete(RequestFile);
            Begin();
        }
        int step = SessionState.GetInt(StepKey, 0);
        if (step == 0) return;
        if (step == 1 && EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
            return;
        }
        if (!SessionState.GetBool(EnteredKey, false))
        {
            SessionState.SetBool(EnteredKey, true);
            SessionState.SetFloat(TimeKey, (float)Now);
            try { Enter(step); } catch (Exception e) { Fail(e); }
            return;
        }

        bool wantsPlay = step == 4 || step == 6;
        bool wantsStop = step == 5 || step == 7;
        if ((wantsPlay && !EditorApplication.isPlaying) || (wantsStop && EditorApplication.isPlayingOrWillChangePlaymode)
            || EditorApplication.isCompiling)
        {
            SessionState.SetFloat(TimeKey, (float)Now);
            return;
        }
        InternalEditorUtility.RepaintAllViews(); // an editor behind other windows does not repaint on its own
        if (Now - SessionState.GetFloat(TimeKey, 0f) < Wait[step]) return;
        if (RestoreIfMinimized()) { SessionState.SetFloat(TimeKey, (float)Now - Wait[step] + 1.5f); return; } // let it repaint

        try { Leave(step); } catch (Exception e) { Fail(e); return; }
        int next = step + 1 < Wait.Length ? step + 1 : 0;
        SessionState.SetInt(StepKey, next);
        SessionState.SetBool(EnteredKey, false);
        if (next == 0)
        {
            File.WriteAllText(DoneFile, "ok");
            Debug.Log("PONG: report screenshots saved to " + OutDir);
        }
    }

    private static void Enter(int step)
    {
        switch (step)
        {
            case 1:
                EditorApplication.ExecuteMenuItem("Window/Layouts/Default");
                ClearConsole();
                EditorSceneManager.OpenScene(PongSceneBuilder.ScenePath, OpenSceneMode.Single);
                Selection.activeGameObject = GameObject.Find("Brain");
                FocusGameView();
                break;
            case 2:
                ShowOnly(GameObject.Find("Ball"), typeof(MoveBall), typeof(CircleCollider2D));
                break;
            case 3:
                ShowOnly(GameObject.FindWithTag("backwall"), typeof(BoxCollider2D));
                break;
            case 4:
            case 6:
                ClearConsole();
                Selection.activeGameObject = GameObject.Find("Brain");
                FocusGameView();
                EditorApplication.isPlaying = true;
                break;
            case 5:
            case 7:
                EditorApplication.isPlaying = false;
                break;
        }
    }

    private static void Leave(int step)
    {
        switch (step)
        {
            case 1: Capture("01_scene_brain_inspector.png"); break;
            case 2: Capture("02_ball_moveball.png"); break;
            case 3: Capture("03_backwall_tag_layer.png"); break;
            case 4: Capture("04_play_lr011.png"); break;
            case 5: SetBrain(b => b.FindProperty("useBounceRaycast").boolValue = true); break;
            case 6: Capture("05_play_bounce.png"); break;
            case 7:
                EditorSceneManager.OpenScene(PongSceneBuilder.ScenePath, OpenSceneMode.Single); // discards the temporary change
                break;
        }
    }

    /// <summary>Selects an object and folds every component except the given ones, so they fit in the Inspector.</summary>
    private static void ShowOnly(GameObject go, params Type[] keep)
    {
        foreach (var c in go.GetComponents<Component>())
            InternalEditorUtility.SetIsInspectorExpanded(c, Array.IndexOf(keep, c.GetType()) >= 0);
        Selection.activeGameObject = go;
        ActiveEditorTracker.sharedTracker.ForceRebuild();
    }

    /// <summary>Changes the Brain component in the open scene; the scene is never saved.</summary>
    private static void SetBrain(Action<SerializedObject> change)
    {
        var brain = UnityEngine.Object.FindAnyObjectByType<Brain>();
        var so = new SerializedObject(brain);
        change(so);
        so.ApplyModifiedPropertiesWithoutUndo();
        Selection.activeGameObject = brain.gameObject;
    }

    private static void FocusGameView()
    {
        var gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
        if (gameViewType != null) EditorWindow.GetWindow(gameViewType, false, null, true);
    }

    private static void ClearConsole()
    {
        Type.GetType("UnityEditor.LogEntries,UnityEditor")?.GetMethod("Clear")?.Invoke(null, null);
    }

    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int cmd);

    /// <summary>A minimized window cannot be captured: restore it without taking the focus (SW_SHOWNOACTIVATE).</summary>
    private static bool RestoreIfMinimized()
    {
        uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        bool restored = false;
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == own && IsWindowVisible(h) && IsIconic(h)) { ShowWindow(h, 4); restored = true; }
            return true;
        }, IntPtr.Zero);
        return restored;
    }

    private static IntPtr LargestEditorWindow()
    {
        uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        IntPtr best = IntPtr.Zero;
        long bestArea = 0;
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == own && IsWindowVisible(h) && GetWindowRect(h, out RECT r))
            {
                long area = (long)(r.Right - r.Left) * (r.Bottom - r.Top);
                if (area > bestArea) { bestArea = area; best = h; }
            }
            return true;
        }, IntPtr.Zero);
        return best;
    }
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int w, int h);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr hdc, IntPtr bmp, uint start, uint lines, byte[] bits, ref BITMAPINFOHEADER info, uint usage);

    /// <summary>
    /// Copies the main editor window with PrintWindow, which also works while the window is behind other
    /// windows, so the screenshots never take the screen away from whoever is using the computer.
    /// </summary>
    private static void Capture(string file)
    {
        IntPtr hwnd = LargestEditorWindow(); // MainWindowHandle can briefly point to a small popup
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out RECT r))
            throw new InvalidOperationException("Editor window not found; screenshot not taken: " + file);
        int w = r.Right - r.Left, h = r.Bottom - r.Top;
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), bmp = CreateCompatibleBitmap(screen, w, h);
        IntPtr old = SelectObject(mem, bmp);
        try
        {
            if (!PrintWindow(hwnd, mem, 2)) // PW_RENDERFULLCONTENT
                throw new InvalidOperationException("PrintWindow failed: " + file);
            var info = new BITMAPINFOHEADER { biSize = Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = h, biPlanes = 1, biBitCount = 32 };
            var bgra = new byte[w * h * 4];
            SelectObject(mem, old);
            GetDIBits(mem, bmp, 0, (uint)h, bgra, ref info, 0); // bottom-up rows, as Texture2D expects
            var rgba = new Color32[w * h];
            for (int i = 0; i < rgba.Length; i++)
                rgba[i] = new Color32(bgra[i * 4 + 2], bgra[i * 4 + 1], bgra[i * 4], 255);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(rgba);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        finally
        {
            DeleteObject(bmp);
            DeleteDC(mem);
            ReleaseDC(IntPtr.Zero, screen);
        }
        Debug.Log("PONG: captured " + file);
    }

    private static void Fail(Exception e)
    {
        SessionState.SetInt(StepKey, 0);
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        File.WriteAllText(DoneFile, "error: " + e);
        Debug.LogException(e);
    }
}
