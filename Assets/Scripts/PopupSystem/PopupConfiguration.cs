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

        public Popup.PopupButtonEvent onClick;
    }

    public static PopupConfiguration Default 
        => new PopupConfiguration();

    public string Title = "";
    public string Message = "";
    public float Lifetime = float.PositiveInfinity;

    public bool UsingBlocker = false;
    public bool Veiling = false;

    public List<Button> buttons = new List<Button>();
}
