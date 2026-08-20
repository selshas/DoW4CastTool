using UnityEngine;
using System.Collections.Generic;

public class PopupConfiguration
{
    public class Button
    {
        public string Label = "-";
        public static Button Default = new Button();

        public Color Color = Color.white;
        public Sprite Sprite = null;

        public Popup.PopupButtonEvent OnClick;
    }

    public static PopupConfiguration Default 
        => new PopupConfiguration();

    /// <summary>
    /// Give a title for the popup.
    /// </summary>
    public string Title = "";

    /// <summary>
    /// Give a arbitrary string value for the popup.
    /// </summary>
    public string Message = "";

    /// <summary>
    /// Set a lifetime for the popup. the popup will automatically be destroyed after given seconds.
    /// </summary>
    public float Lifetime = float.PositiveInfinity;

    /// <summary>
    /// Blocks interactions with the UI elements including other popups under the current active popup layer.
    /// </summary>
    public bool UsingBlocker = false;

    /// <summary>
    /// Dims UI elements under the active popup including other popups under the current active popup layer.
    /// </summary>
    public bool Veiling = false;

    /// <summary>
    /// Configurates buttons on the popup.
    /// </summary>
    public List<Button> Buttons = new List<Button>();
}
