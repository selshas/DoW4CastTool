using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// TEMPORARY (#70): logs the cursor pipeline once a second to Player.log, to find what stops when the overlay's cursor ring freezes.
/// The frame count, GetCursorPos and ScreenToClient (with their errors), the window handle in use against the process's current main
/// window, the window's extended style, focus, the cursor lock, and the UI raycast hits. Delete this file once #70 is solved.
/// </summary>
public class CursorDiagnostics : MonoBehaviour
{
    private const float LogInterval = 1.0f;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out Win32API.POINT point);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ScreenToClient(IntPtr window, ref Win32API.POINT point);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr window);

    private float nextLogTime;

    /// <summary>
    /// Starts logging with the first scene, for the whole run.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartLogging()
    {
        var host = new GameObject(nameof(CursorDiagnostics));
        DontDestroyOnLoad(host);
        host.AddComponent<CursorDiagnostics>();

        return;
    }

    /// <summary>
    /// Logs one line of the cursor pipeline's state every LogInterval seconds (unscaled time).
    /// </summary>
    private void Update()
    {
        if (Time.unscaledTime < nextLogTime)
            return;

        nextLogTime = Time.unscaledTime + LogInterval;

        var gotCursor = GetCursorPos(out var screenPoint);
        var cursorError = (gotCursor) ? 0 : Marshal.GetLastWin32Error();

        var clientPoint = screenPoint;
        var usedWindow = ApplicationSetup.hWnd;
        var converted = ScreenToClient(usedWindow, ref clientPoint);
        var convertError = (converted) ? 0 : Marshal.GetLastWin32Error();

        var currentMainWindow = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        var exStyle = (long)GetWindowLongPtr(usedWindow, -20);
        var raycastHits = (UIRaycastTracker.Instance != null) ? UIRaycastTracker.Instance.ResultCount : -1;

        Debug.Log($"[CursorDiagnostics] frame={Time.frameCount} t={Time.unscaledTime:F1} "
            + $"screen=({screenPoint.x},{screenPoint.y}) ok={gotCursor} err={cursorError} "
            + $"client=({clientPoint.x},{clientPoint.y}) ok={converted} err={convertError} "
            + $"viewport={ApplicationSetup.GetCursorViewportPosition()} screenSize={Screen.width}x{Screen.height} "
            + $"hWnd={usedWindow} valid={IsWindow(usedWindow)} mainWindow={currentMainWindow} foreground={GetForegroundWindow()} "
            + $"exStyle=0x{exStyle:X8} focused={Application.isFocused} lock={Cursor.lockState} raycastHits={raycastHits}");

        return;
    }
}
