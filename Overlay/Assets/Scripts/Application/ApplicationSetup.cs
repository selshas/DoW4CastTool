using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Set environmental condition when the application has been started.
/// </summary>
public class ApplicationSetup : GlobalSingletonBehaviour<ApplicationSetup>
{
    public static bool InteractionMode
    {
        get => _interactionMode;
        set
        {
            _interactionMode = value;

            if (!value)
                SetClickThrough(true);
        }
    }
    private static bool _interactionMode = true;

    private const int GWL_EXSTYLE = -20;

    private const long WS_EX_LAYERED = 0x00080000;
    private const long WS_EX_TRANSPARENT = 0x00000020L;

    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020; // Applies a style change made by SetWindowLong (see SetClickThrough).

    public static IntPtr hhook_kbinput = IntPtr.Zero;
    public static IntPtr hhook_mbinput = IntPtr.Zero;
    public static IntPtr hWnd { get; private set; }

    public static System.Diagnostics.Process proc { get; private set; }

    public bool IsLoaded { get; private set; } = false;
    public List<UtilityAppBase> UtilityApps = new List<UtilityAppBase>();

    /// <summary>
    /// Configures application environment, window style, and transparency.
    /// </summary>
    protected override void OnInitialize()
    {
        proc = System.Diagnostics.Process.GetCurrentProcess();
        hWnd = proc.MainWindowHandle;

        Application.runInBackground = true;
        Application.targetFrameRate = 60;

#if !UNITY_EDITOR
        Win32API.Margin margin = new Win32API.Margin { cx_left = -1 };
        Win32API.DwmExtendFrameIntoClientArea(hWnd, ref margin);

        long style = Win32API.GetWindowLongA(hWnd, GWL_EXSTYLE);
        Win32API.SetWindowLongA(hWnd, GWL_EXSTYLE, style | WS_EX_LAYERED);

        Win32API.SetWindowPos(hWnd, new IntPtr(-1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_FRAMECHANGED);
#endif

        IsLoaded = true;

        return;
    }

    /// <summary>
    /// Makes the window let clicks through (WS_EX_TRANSPARENT) or take them. Only when that changes, and applied with SWP_FRAMECHANGED:
    /// setting the extended style every frame without applying it is suspected of stopping DWM from showing the overlay's new frames
    /// (#70: a SWP_FRAMECHANGED notification brings them back).
    /// </summary>
    private static void SetClickThrough(bool clickThrough)
    {
#if !UNITY_EDITOR
        var style = Win32API.GetWindowLongA(hWnd, GWL_EXSTYLE);
        var clickThroughApplied = ((style & WS_EX_TRANSPARENT) != 0);
        if (clickThroughApplied == clickThrough)
            return;

        style = (clickThrough)
            ? style | WS_EX_TRANSPARENT
            : style & ~WS_EX_TRANSPARENT;
        Win32API.SetWindowLongA(hWnd, GWL_EXSTYLE, style);
        Win32API.SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
#endif

        return;
    }

    public void Wakeup()
    {
        Win32API.BringWindowToTop(proc.MainWindowHandle);
        Win32API.SetActiveWindow(proc.MainWindowHandle);
        Win32API.AllowSetForegroundWindow(proc.Id);
        Win32API.SetForegroundWindow(proc.MainWindowHandle);
        Win32API.SetFocus(proc.MainWindowHandle);

        return;
    }

    /// <summary>
    /// Converts the OS cursor position to Unity viewport coordinates.
    /// In the editor, the process's window is the Editor's, not the Game view's: Unity's own mouse position is in the Game view's pixels.
    /// </summary>
    public static Vector2 GetCursorViewportPosition()
    {
#if UNITY_EDITOR
        return Mouse.current.position.ReadValue();
#else
        Win32API.GetCursorPos(out Win32API.POINT cursorPoint);
        if (hWnd != IntPtr.Zero)
            Win32API.ScreenToClient(hWnd, ref cursorPoint);

        return new Vector2(cursorPoint.x, Screen.height - cursorPoint.y);
#endif
    }

    private void Update()
    {
        if (!InteractionMode)
            return;


        Cursor.lockState = (Application.isFocused)
            ? CursorLockMode.Confined
            : CursorLockMode.None;

        if (UIRaycastTracker.Instance.ResultCount > 0)
            SetClickThrough(false);
        else
            SetClickThrough(true);

        return;
    }

} // end of class