using System;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DoW4CastTool.Mod;

/// <summary>
/// Notifies of the left clicks on its UI object: an IPointerClickHandler, declared at its registration (an interop interface is a class).
/// </summary>
public class ClickHandler : MonoBehaviour
{
    public Action Clicked;

    public ClickHandler(IntPtr pointer) : base(pointer) { }

    /// <summary>
    /// Registers the type in the game. Called once, before any is added to an object.
    /// </summary>
    public static void Register()
    {
        ClassInjector.RegisterTypeInIl2Cpp<ClickHandler>(new RegisterTypeOptions
        {
            Interfaces = new[] { typeof(IEventSystemHandler), typeof(IPointerClickHandler) },
        });

        return;
    }

    /// <summary>
    /// Implements IPointerClickHandler. Called by the event system, outside the core: a failure is logged.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        try
        {
            Clicked?.Invoke();
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Failed to handle a click: {exception}");
        }

        return;
    }
}
