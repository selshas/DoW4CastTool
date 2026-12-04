using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Ends the process if it is still running a while after the app started quitting. Closing the overlay from the Windows taskbar runs the
/// whole C# shutdown, but Unity's native main loop (MainMessageLoop) then never gets its final quit message and spins, windowless, forever.
/// The timer is native (a Windows timer queue calling TerminateProcess): no managed code runs once Unity has shut it down.
/// Builds only: in the editor, quitting is leaving play mode, and the process is the editor's.
/// </summary>
public static class QuitWatchdog
{
    private const uint GraceMilliseconds = 5000; // A normal shutdown ends well before.
    private const uint WT_EXECUTEONLYONCE = 0x00000008;
    private static readonly IntPtr CurrentProcess = new IntPtr(-1); // GetCurrentProcess()'s pseudo handle.

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string procName);

    [DllImport("kernel32.dll")]
    private static extern bool CreateTimerQueueTimer(out IntPtr timer, IntPtr timerQueue, IntPtr callback, IntPtr parameter, uint dueTime, uint period, uint flags);

    /// <summary>
    /// Arms the watchdog when the app starts quitting.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void WatchQuitting()
    {
#if !UNITY_EDITOR
        Application.quitting += StartCountdown;
#endif

        return;
    }

    /// <summary>
    /// Starts the native timer: it calls TerminateProcess(parameter, timerOrWaitFired), i.e. this process, exit code 1 (TRUE).
    /// A process that ended normally meanwhile takes the timer with it.
    /// </summary>
    private static void StartCountdown()
    {
        var terminateProcess = GetProcAddress(GetModuleHandle("kernel32.dll"), "TerminateProcess");
        CreateTimerQueueTimer(out _, IntPtr.Zero, terminateProcess, CurrentProcess, GraceMilliseconds, 0, WT_EXECUTEONLYONCE);

        return;
    }
}
