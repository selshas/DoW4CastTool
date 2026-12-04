using System;
using AOT;
using SharpHook.Data;
using SharpHook.Native;
using SharpHook.Providers;

/// <summary>
/// The native global hook (UioHookProvider) for IL2CPP. IL2CPP hands native code only static methods marked with MonoPInvokeCallback,
/// while SharpHook's global hooks register their instance method (BasicGlobalHookBase.HandleHookEvent), which throws NotSupportedException.
/// This provider registers its static DispatchToHook with the native hook instead, which forwards each event to the hook's method.
/// Works the same with Mono and in the editor.
/// </summary>
public class Il2CppGlobalHookProvider : IGlobalHookProvider
{
    // One native hook per process: its callback is static, so the global hook's method it forwards to is too.
    private static DispatchProc hookDispatchProc;
    private static readonly DispatchProc dispatchToHook = DispatchToHook; // Kept referenced while native code holds it.

    private readonly UioHookProvider nativeProvider = UioHookProvider.Instance;

    public bool KeyTypedEnabled
    {
        get => nativeProvider.KeyTypedEnabled;
        set => nativeProvider.KeyTypedEnabled = value;
    }

    /// <summary>
    /// Keeps the global hook's callback, and registers the static forwarder with the native hook (or unsets it with null).
    /// </summary>
    public void SetDispatchProc(DispatchProc dispatchProc, IntPtr userData)
    {
        hookDispatchProc = dispatchProc;

        var nativeDispatchProc = (dispatchProc == null)
            ? null
            : dispatchToHook;
        nativeProvider.SetDispatchProc(nativeDispatchProc, userData);

        return;
    }

    /// <summary>
    /// Called by the native hook for each event: forwards it to the global hook's callback.
    /// </summary>
    [MonoPInvokeCallback(typeof(DispatchProc))]
    private static void DispatchToHook(ref UioHookEvent e, IntPtr userData)
        => hookDispatchProc?.Invoke(ref e, userData);

    /// <summary>
    /// Runs the native hook, blocking the thread until it is stopped.
    /// </summary>
    public UioHookResult Run()
        => nativeProvider.Run();

    /// <summary>
    /// Runs the native keyboard-only hook, blocking the thread until it is stopped.
    /// </summary>
    public UioHookResult RunKeyboard()
        => nativeProvider.RunKeyboard();

    /// <summary>
    /// Runs the native mouse-only hook, blocking the thread until it is stopped.
    /// </summary>
    public UioHookResult RunMouse()
        => nativeProvider.RunMouse();

    /// <summary>
    /// Stops the native hook.
    /// </summary>
    public UioHookResult Stop()
        => nativeProvider.Stop();
}
