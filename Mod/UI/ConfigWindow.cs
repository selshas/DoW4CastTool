using UnityEngine;
using UnityEngine.InputSystem;

namespace DoW4CastTool.Mod;

/// <summary>
/// The mod's configuration window, drawn by IMGUI. Available whether the overlay is on or off.
/// </summary>
public class ConfigWindow
{
    // In pixels on a screen of the reference height: scaled up by the actual one's.
    private const float ReferenceScreenHeight = 1080.0f;
    private const float Width = 360.0f;
    private const float HeaderHeight = 36.0f;
    private const float RowHeight = 32.0f;
    private const float RowSpacing = 8.0f;
    private const float Padding = 16.0f;
    private const float TextInset = 8.0f;
    private const float FontSize = 16.0f;

    private const int MaxRowCount = 6;
    private const int MaxTitleLength = 64;

    private static readonly Color WindowColor = new Color(0.08f, 0.08f, 0.1f, 0.95f);
    private static readonly Color ButtonColor = new Color(0.25f, 0.27f, 0.32f);
    private static readonly Color FieldColor = new Color(0.02f, 0.02f, 0.03f);

    /// <summary>
    /// Returns whether the cursor is on the window: clicks are the window's.
    /// </summary>
    public static bool HasCursor { get; private set; }

    /// <summary>
    /// Returns whether a text is being typed in the window: the keys are the window's.
    /// </summary>
    public static bool IsTyping { get; private set; }

    private readonly ModCore core;
    private readonly ActionBlocker mouseBlocker = new ActionBlocker(control => control.device.TryCast<Mouse>() != null && control.name != "position", false);
    private readonly ActionBlocker keyboardBlocker = new ActionBlocker(control => control.device.TryCast<Keyboard>() != null, false);

    private bool isOpen;

    private Rect window = new Rect(64.0f, 64.0f, 0.0f, 0.0f); // In screen pixels, y downward.
    private bool isDragged;
    private Vector2 grabOffset; // From the window's corner to the cursor dragging it.

    private int rowCount; // Laid out so far in this drawing.
    private Rect titleField;

    private float scale;
    private GUIStyle windowStyle;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle fieldStyle;

    public ConfigWindow(ModCore core) => this.core = core;

    /// <summary>
    /// Opens or closes the window.
    /// </summary>
    public void Toggle() => SetOpen(!isOpen);

    /// <summary>
    /// Opens or closes the window. Closing it ends the typing and the dragging.
    /// </summary>
    public void SetOpen(bool open)
    {
        isOpen = open;
        isDragged = false;

        IsTyping = false;
        GUIUtility.keyboardControl = 0;

        return;
    }

    /// <summary>
    /// Keeps the window's input from the game. Called each frame.
    /// </summary>
    public void Update()
    {
        HasCursor = isOpen && IsCursorOnWindow();

        mouseBlocker.SetBlocked(HasCursor);
        keyboardBlocker.SetBlocked(IsTyping);

        return;
    }

    /// <summary>
    /// Returns whether the cursor is on the window. While a button is held, it stays where the press was.
    /// </summary>
    private bool IsCursorOnWindow()
    {
        var mouse = Mouse.current;
        if (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed)
            return HasCursor;

        var mousePosition = mouse.position.ReadValue();

        return window.Contains(new Vector2(mousePosition.x, Screen.height - mousePosition.y));
    }

    /// <summary>
    /// Draws the window and handles its events. Called by Unity's OnGUI: several times a frame.
    /// </summary>
    public void Draw()
    {
        if (!isOpen)
            return;

        PrepareStyles();
        HandleFocus();
        HandleDragging();

        rowCount = 0;
        GUI.Box(window, new GUIContent(""), windowStyle);
        GUI.Label(new Rect(window.x, window.y, window.width, HeaderHeight * scale), new GUIContent("DoW4 Cast Tool"), titleStyle);
        DrawOverlayRow();
        DrawAppPanelRow();
        DrawHelpersRow();
        DrawTitleRows();
        DrawCloseButton();

        return;
    }

    /// <summary>
    /// Draws the button closing the window, at the header's right end.
    /// </summary>
    private void DrawCloseButton()
    {
        var size = HeaderHeight * scale;
        if (GUI.Button(new Rect(window.xMax - size, window.y, size, size), new GUIContent("X"), buttonStyle))
            SetOpen(false);

        return;
    }

    /// <summary>
    /// Draws the button turning the overlay on and off.
    /// </summary>
    private void DrawOverlayRow()
    {
        if (DrawToggle("Toggle Overlay", core.Active))
            core.Toggle();

        return;
    }

    /// <summary>
    /// Draws the button showing and hiding the panel of the apps' toggles.
    /// </summary>
    private void DrawAppPanelRow()
    {
        if (DrawToggle("Toggle App Panel", ModConfig.AppPanelVisible.Value))
            ModConfig.AppPanelVisible.Value = !ModConfig.AppPanelVisible.Value;

        return;
    }

    /// <summary>
    /// Draws the button showing and hiding the canvases' helpers.
    /// </summary>
    private void DrawHelpersRow()
    {
        if (DrawToggle($"Toggle Helpers [{ModConfig.HelpersKey}]", ModConfig.HelpersVisible.Value))
            ModConfig.HelpersVisible.Value = !ModConfig.HelpersVisible.Value;

        return;
    }

    /// <summary>
    /// Draws a row's button telling the state it toggles. Returns whether it was clicked.
    /// </summary>
    private bool DrawToggle(string label, bool isOn)
    {
        var state = (isOn)
            ? "On"
            : "Off";

        return GUI.Button(GetNextRow(), new GUIContent($"{label}  ({state})"), buttonStyle);
    }

    /// <summary>
    /// Draws the match title: automatic, or the one typed.
    /// </summary>
    private void DrawTitleRows()
    {
        GUI.Label(GetNextRow(), new GUIContent("Match title"), labelStyle);

        var mode = (ModConfig.AutoTitle.Value)
            ? "Auto (map name)"
            : "Custom";
        if (GUI.Button(GetNextRow(), new GUIContent(mode), buttonStyle))
            ModConfig.AutoTitle.Value = !ModConfig.AutoTitle.Value;

        titleField = GetNextRow();
        if (ModConfig.AutoTitle.Value)
        {
            IsTyping = false;
            GUI.Label(titleField, new GUIContent(MatchDataManager.MatchData?.MapName ?? "(no match)"), labelStyle);
            return;
        }

        GUI.Box(titleField, new GUIContent(""), fieldStyle);

        var controlId = GUIUtility.GetControlID(FocusType.Keyboard, titleField);
        var content = new GUIContent(ModConfig.CustomTitle.Value);
        var textArea = new Rect(titleField.x + (TextInset * scale), titleField.y, titleField.width - (TextInset * scale * 2.0f), titleField.height);
        GUI.DoTextField(textArea, controlId, content, false, MaxTitleLength, labelStyle);
        IsTyping = (GUIUtility.keyboardControl == controlId);

        if (content.text != ModConfig.CustomTitle.Value)
            ModConfig.CustomTitle.Value = content.text;

        return;
    }

    /// <summary>
    /// Ends the typing by the Enter key, or a click out of the field.
    /// </summary>
    private static bool EndsTyping(Event current, Rect field) => current.type switch
    {
        EventType.MouseDown => !field.Contains(current.mousePosition),
        EventType.KeyDown => current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter,
        _ => false,
    };

    /// <summary>
    /// Takes the focus from the field when the typing ends.
    /// </summary>
    private void HandleFocus()
    {
        if (!IsTyping || !EndsTyping(Event.current, titleField))
            return;

        GUIUtility.keyboardControl = 0;

        return;
    }

    /// <summary>
    /// Moves the window dragged by its header, keeping it on the screen.
    /// </summary>
    private void HandleDragging()
    {
        var current = Event.current;
        var headerHeight = HeaderHeight * scale;
        var header = new Rect(window.x, window.y, window.width - headerHeight, headerHeight); // Without the close button, a square.

        if (current.type == EventType.MouseDown && header.Contains(current.mousePosition))
        {
            isDragged = true;
            grabOffset = current.mousePosition - window.position;
        }

        if (!Mouse.current.leftButton.isPressed)
            isDragged = false;

        if (isDragged)
            window.position = current.mousePosition - grabOffset;

        window.x = Mathf.Clamp(window.x, 0.0f, Mathf.Max(0.0f, Screen.width - window.width));
        window.y = Mathf.Clamp(window.y, 0.0f, Mathf.Max(0.0f, Screen.height - window.height));

        return;
    }

    /// <summary>
    /// Returns the place of the next row.
    /// </summary>
    private Rect GetNextRow()
    {
        var y = HeaderHeight + Padding + (rowCount * (RowHeight + RowSpacing));
        rowCount++;

        return new Rect(
            window.x + (Padding * scale),
            window.y + (y * scale),
            window.width - (Padding * scale * 2.0f),
            RowHeight * scale);
    }

    /// <summary>
    /// Makes the styles and the window's size for the screen, again when its height changes.
    /// </summary>
    private void PrepareStyles()
    {
        var screenScale = Mathf.Max(1.0f, Screen.height / ReferenceScreenHeight);
        if (windowStyle != null && scale == screenScale)
            return;

        scale = screenScale;
        window.width = Width * scale;
        window.height = (HeaderHeight + Padding + (MaxRowCount * (RowHeight + RowSpacing)) - RowSpacing + Padding) * scale;

        windowStyle = CreateStyle(TextAnchor.MiddleCenter, WindowColor);
        titleStyle = CreateStyle(TextAnchor.MiddleCenter);
        labelStyle = CreateStyle(TextAnchor.MiddleLeft);
        buttonStyle = CreateStyle(TextAnchor.MiddleCenter, ButtonColor);
        fieldStyle = CreateStyle(TextAnchor.MiddleLeft, FieldColor);

        return;
    }

    /// <summary>
    /// Creates a style on a background color. (A copy of the skin's is not possible: the game has that stripped.)
    /// </summary>
    private GUIStyle CreateStyle(TextAnchor alignment, Color backgroundColor)
    {
        var background = new Texture2D(1, 1)
        {
            hideFlags = HideFlags.HideAndDontSave, // Kept when the game unloads its unused assets between scenes.
        };
        background.SetPixel(0, 0, backgroundColor);
        background.Apply();

        var style = CreateStyle(alignment);
        style.normal.background = background;

        return style;
    }

    /// <summary>
    /// Creates a style without background, its text scaled.
    /// </summary>
    private GUIStyle CreateStyle(TextAnchor alignment)
    {
        var style = new GUIStyle();
        style.fontSize = Mathf.RoundToInt(FontSize * scale);
        style.alignment = alignment;
        style.clipping = TextClipping.Clip;
        style.normal.textColor = Color.white;

        return style;
    }
}
