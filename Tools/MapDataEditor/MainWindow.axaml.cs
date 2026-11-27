using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace DoW4CastTool.MapDataEditor;

public partial class MainWindow : Window
{
    /// <summary>
    /// The number of players with the default match mode, changed together when fewer players switch the mode: one state in the history.
    /// </summary>
    private readonly record struct PlayerSettings(int MaxPlayerCount, string DefaultMatchMode);

    private readonly MarkerLayer markerLayer;
    private readonly PointEditor pointEditor;
    private readonly AddPointMenu addPointMenu;
    private readonly DeletePointPopup deletePointPopup;
    private readonly History history = new History();
    private readonly TextBox[] nameInputs; // By language, in the order of the map's names: English, Korean.
    private readonly Dictionary<MatchMode, RadioButton> matchModeInputs = new Dictionary<MatchMode, RadioButton>();
    private MapFolder? openedFolder;
    private bool showingMaxPlayerCount; // The input is being set from the map data, not by the user.
    private bool showingMatchMode;      // The radio buttons are being set from the map data, not by the user.
    private bool showingRotation;       // The input is being set from the map data, not by the user.

    public MainWindow()
    {
        InitializeComponent();
        nameInputs = new[] { EnglishNameInput, KoreanNameInput };
        GameModeInput.ItemsSource = GameModes.All;
        MaxPlayerCountInput.Minimum = MapData.MinPlayerCount;
        MaxPlayerCountInput.Maximum = StartMarker.MaxCount; // One start point per player.
        MaxPlayerCountInput.AddHandler(KeyDownEvent, MaxPlayerCountInput_KeyDown, handledEventsToo: true); // Enter is handled by its text box first.
        RotationInput.AddHandler(KeyDownEvent, RotationInput_KeyDown, handledEventsToo: true);
        foreach (var matchMode in MatchMode.All)
        {
            var matchModeInput = new RadioButton
            {
                Content = matchMode.Name,
                GroupName = "DefaultMatchMode",
                MinWidth = 0,
                IsEnabled = false,
            };
            matchModeInput.IsCheckedChanged += (sender, e) =>
            {
                if (matchModeInput.IsChecked == true)
                    OnMatchModeChosen(matchMode);
            };
            MatchModeGrid.Children.Add(matchModeInput);
            matchModeInputs.Add(matchMode, matchModeInput);
        }
        markerLayer = new MarkerLayer(MinimapImage, MarkerCanvas);
        pointEditor = new PointEditor(OverlayCanvas, markerLayer);
        addPointMenu = new AddPointMenu(OverlayCanvas);
        deletePointPopup = new DeletePointPopup(OverlayCanvas, markerLayer);

        // One popup at a time: opening one closes the others.
        markerLayer.PointClicked += point =>
        {
            ClosePopups();
            pointEditor.Open(point);
        };
        markerLayer.PointRightClicked += point =>
        {
            ClosePopups();
            deletePointPopup.Open(point);
        };
        deletePointPopup.DeleteConfirmed += DeletePoint;

        markerLayer.PointMoveCompleted += (point, before)
            => history.Record(before, point.GetPosition(), position => markerLayer.RestorePosition(point, position));
        history.Changed += () =>
        {
            UndoButton.IsEnabled = history.CanUndo;
            RedoButton.IsEnabled = history.CanRedo;
            SaveButton.IsEnabled = history.HasChanges;
        };

        return;
    }

    /// <summary>
    /// Escape closes the popups. Ctrl+Z undoes the last change; Ctrl+Y or Ctrl+Shift+Z redoes it.
    /// (In a text input, Ctrl+Z undoes its text instead: the input handles it first.)
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        var ctrlPressed = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shiftPressed = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var undoPressed = ctrlPressed && (e.Key == Key.Z) && !shiftPressed;
        var redoPressed = ctrlPressed && ((e.Key == Key.Y) || ((e.Key == Key.Z) && shiftPressed));

        if (e.Key == Key.Escape)
            ClosePopups();
        else if (undoPressed)
            ApplyHistory(history.Undo);
        else if (redoPressed)
            ApplyHistory(history.Redo);

        base.OnKeyDown(e);

        return;
    }

    /// <summary>
    /// Undoes the last change, like Ctrl+Z.
    /// </summary>
    private void UndoButton_Click(object? sender, RoutedEventArgs e)
    {
        ApplyHistory(history.Undo);

        return;
    }

    /// <summary>
    /// Redoes the last change undone, like Ctrl+Y.
    /// </summary>
    private void RedoButton_Click(object? sender, RoutedEventArgs e)
    {
        ApplyHistory(history.Redo);

        return;
    }

    /// <summary>
    /// Saves the opened map to its mapData.json, without the points reserved to be removed (the editor keeps them, for undo).
    /// The form over a point is closed first, applying the values typed in it. A failure is shown, and the map stays unsaved.
    /// </summary>
    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        if (openedFolder == null)
            return;

        ClosePopups();
        var problem = openedFolder.Data.FindSaveProblem();
        if (problem != null)
        {
            FolderPathText.Text = $"Not saved. {problem}";
            return;
        }

        try
        {
            openedFolder.Save();
        }
        catch (Exception exception) // The file may be read only, locked, or its folder gone.
        {
            FolderPathText.Text = $"Failed to save '{openedFolder.DirectoryPath}': {exception.Message}";
            return;
        }

        history.MarkSaved();
        FolderPathText.Text = $"{openedFolder.DirectoryPath} (saved)";

        return;
    }

    /// <summary>
    /// Undoes or redoes a change. The popups are closed first: their point may be the one restored, or removed.
    /// </summary>
    private void ApplyHistory(Action undoOrRedo)
    {
        ClosePopups();
        undoOrRedo();

        return;
    }

    /// <summary>
    /// Closes the form over a point (committing its values), the menu adding a point, and the popup deleting one.
    /// </summary>
    private void ClosePopups()
    {
        pointEditor.Close();
        addPointMenu.Close();
        deletePointPopup.Close();

        return;
    }

    /// <summary>
    /// Clicking empty space of the map area (not a marker, not a popup) closes the popups.
    /// Right clicking empty space of the minimap opens the menu adding a point there.
    /// </summary>
    private void MapArea_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        ClosePopups();

        var pixelPosition = markerLayer.GetPixelPosition(e);
        var rightClickedOnMap = e.GetCurrentPoint(this).Properties.IsRightButtonPressed && (pixelPosition != null);
        if ((openedFolder != null) && rightClickedOnMap)
            OpenAddPointMenu(openedFolder.Data, pixelPosition!.Value, e.GetPosition(OverlayCanvas));

        return;
    }

    /// <summary>
    /// Opens the menu adding a point at the position (in minimap pixels), shown at the menu position on the overlay.
    /// A start point is disabled once there are <see cref="StartMarker.MaxCount"/>; a victory point is offered only in Domination.
    /// </summary>
    private void OpenAddPointMenu(MapData data, Point pixelPosition, Point menuPosition)
    {
        var startPointsFilled = (data.StartPoints.Count >= StartMarker.MaxCount);
        var items = new List<AddPointMenu.Item>
        {
            new AddPointMenu.Item(StartMarker.CreateIcon(), "Start Point", StartMarker.MenuColors, (startPointsFilled) ? null : () => AddStartPoint(data, pixelPosition)),
            CreateStrategicPointItem(data, "Requisition", StrategicPoint.Requisition, pixelPosition),
            CreateStrategicPointItem(data, "Power", StrategicPoint.Power, pixelPosition),
        };
        if (data.IsPlayedInDomination())
            items.Add(CreateStrategicPointItem(data, "Victory Point", StrategicPoint.VictoryPoint, pixelPosition));

        addPointMenu.Open(menuPosition, items);

        return;
    }

    /// <summary>
    /// Creates the menu item adding a strategic point of the type at the position (in minimap pixels), in the type's colors.
    /// </summary>
    private AddPointMenu.Item CreateStrategicPointItem(MapData data, string label, string type, Point pixelPosition)
        => new AddPointMenu.Item(StrategicPointMarker.CreateIcon(type), label, StrategicPointMarker.GetMenuColors(type), () => AddStrategicPoint(data, type, pixelPosition));

    /// <summary>
    /// Adds a start point at the position (in minimap pixels), lettered next.
    /// </summary>
    private void AddStartPoint(MapData data, Point pixelPosition)
    {
        var startPoint = new MapPoint();
        startPoint.SetPixelPosition(pixelPosition.X, pixelPosition.Y, markerLayer.MapPixelSize);
        ChangePoints(data.StartPoints, points => points.Add(startPoint));

        return;
    }

    /// <summary>
    /// Adds a strategic point of the type at the position (in minimap pixels).
    /// </summary>
    private void AddStrategicPoint(MapData data, string type, Point pixelPosition)
    {
        var strategicPoint = new StrategicPoint { Type = type };
        strategicPoint.SetPixelPosition(pixelPosition.X, pixelPosition.Y, markerLayer.MapPixelSize);
        ChangePoints(data.StrategicPoints, points => points.Add(strategicPoint));

        return;
    }

    /// <summary>
    /// Changes a list of points of the opened map (adding or removing points), records it in the history,
    /// and shows the markers again. The list's contents are its state: undoing restores them as they were.
    /// </summary>
    private void ChangePoints<T>(List<T> points, Action<List<T>> change) where T : MapPoint
    {
        var before = points.ToList();
        change(points);
        var after = points.ToList();

        history.Record(before, after, state => RestorePoints(points, state));
        ShowPoints(openedFolder!);

        return;
    }

    /// <summary>
    /// Restores a list of points of the opened map to the state (from the history), and shows the markers again.
    /// </summary>
    private void RestorePoints<T>(List<T> points, List<T> state) where T : MapPoint
    {
        points.Clear();
        points.AddRange(state);
        ShowPoints(openedFolder!);

        return;
    }

    /// <summary>
    /// Deletes the point from the map data. The markers are shown again, so the remaining start points are lettered anew.
    /// </summary>
    private void DeletePoint(MapPoint point)
    {
        if (openedFolder == null)
            return;

        var data = openedFolder.Data;
        if (point is StrategicPoint strategicPoint)
            ChangePoints(data.StrategicPoints, points => points.Remove(strategicPoint));
        else
            ChangePoints(data.StartPoints, points => points.Remove(point));

        return;
    }

    /// <summary>
    /// Enter applies the name typed.
    /// </summary>
    private void NameInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        CommitName((TextBox)sender!);
        e.Handled = true;

        return;
    }

    /// <summary>
    /// Leaving a name input applies the name typed.
    /// </summary>
    private void NameInput_LostFocus(object? sender, RoutedEventArgs e)
    {
        CommitName((TextBox)sender!);

        return;
    }

    /// <summary>
    /// Sets the opened map's name in the input's language to the name typed (trimmed), and records it in the history.
    /// The same name as before changes nothing. Missing languages before it are added empty.
    /// </summary>
    private void CommitName(TextBox input)
    {
        if (openedFolder == null)
            return;

        var names = openedFolder.Data.Names;
        var language = Array.IndexOf(nameInputs, input);
        var name = (input.Text ?? "").Trim();
        var currentName = (language < names.Count) ? names[language] : "";
        if (name == currentName)
        {
            input.Text = currentName;
            return;
        }

        if ((language == 0) && (name == ""))
        {
            input.Text = currentName;
            FolderPathText.Text = "The English name cannot be empty: it is shown when the Korean name is empty.";
            return;
        }

        var before = names.ToList();
        while (names.Count <= language)
            names.Add("");

        names[language] = name;
        history.Record(before, names.ToList(), state => RestoreNames(names, state));
        ShowNames(names);

        return;
    }

    /// <summary>
    /// Restores the map's names to the state (from the history), and shows them.
    /// </summary>
    private void RestoreNames(List<string> names, List<string> state)
    {
        names.Clear();
        names.AddRange(state);
        ShowNames(names);

        return;
    }

    /// <summary>
    /// Shows the map's names in the inputs, each in its language's input; empty if the map has no name in it.
    /// </summary>
    private void ShowNames(List<string> names)
    {
        for (var language = 0; language < nameInputs.Length; language++)
            nameInputs[language].Text = (language < names.Count) ? names[language] : "";

        return;
    }

    /// <summary>
    /// Sets the opened map's game mode to the one chosen, and records it in the history. The same mode (in any letter case) changes nothing.
    /// </summary>
    private void GameModeInput_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if ((openedFolder == null) || (GameModeInput.SelectedItem is not string gameMode))
            return;

        var data = openedFolder.Data;
        if (string.Equals(gameMode, data.GameMode, StringComparison.OrdinalIgnoreCase))
            return;

        ClosePopups(); // The menu adding a point offers victory points by the game mode.
        var before = data.GameMode;
        data.GameMode = gameMode;
        history.Record(before, gameMode, state => RestoreGameMode(data, state));
        ShowPoints(openedFolder); // Victory points are reserved to be removed outside Domination.

        return;
    }

    /// <summary>
    /// Restores the map's game mode to the state (from the history), and shows it.
    /// </summary>
    private void RestoreGameMode(MapData data, string state)
    {
        data.GameMode = state;
        ShowGameMode(state);
        ShowPoints(openedFolder!);

        return;
    }

    /// <summary>
    /// Selects the game mode in the dropdown (in any letter case). A mode not in the list leaves nothing selected; the map keeps it as it is.
    /// </summary>
    private void ShowGameMode(string gameMode)
    {
        GameModeInput.SelectedItem = GameModes.All.FirstOrDefault(mode => string.Equals(mode, gameMode, StringComparison.OrdinalIgnoreCase));

        return;
    }

    /// <summary>
    /// A spin step (button or key) applies the number of players at once. Typing is applied on Enter or leaving the input instead:
    /// a spin leaves the formatted value as the text, while text being typed is not formatted yet.
    /// </summary>
    private void MaxPlayerCountInput_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        var typing = (MaxPlayerCountInput.Text != e.NewValue?.ToString(MaxPlayerCountInput.FormatString, MaxPlayerCountInput.NumberFormat));
        if (showingMaxPlayerCount || typing || (e.NewValue == null))
            return;

        ChangeMaxPlayerCount((int)e.NewValue.Value);

        return;
    }

    /// <summary>
    /// Enter applies the number of players typed.
    /// </summary>
    private void MaxPlayerCountInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CommitTypedMaxPlayerCount();

        return;
    }

    /// <summary>
    /// Leaving the input applies the number of players typed.
    /// </summary>
    private void MaxPlayerCountInput_LostFocus(object? sender, RoutedEventArgs e)
    {
        CommitTypedMaxPlayerCount();

        return;
    }

    /// <summary>
    /// Applies the number typed: read from the text, since the input itself silently refuses a number out of its range
    /// (keeping its value, but showing the typed text). Not a number shows the map's number again.
    /// </summary>
    private void CommitTypedMaxPlayerCount()
    {
        if (openedFolder == null)
            return;

        var count = int.TryParse(MaxPlayerCountInput.Text, out var typedCount)
            ? typedCount
            : openedFolder.Data.MaxPlayerCount;
        ChangeMaxPlayerCount(count);

        return;
    }

    /// <summary>
    /// Sets the opened map's number of players, clamped into the input's range (e.g. 1 is 2), records it in the history, and shows it.
    /// The same number changes nothing, but is shown again (e.g. after a refused text).
    /// </summary>
    private void ChangeMaxPlayerCount(int typedOrSpunCount)
    {
        if (openedFolder == null)
            return;

        var count = (int)Math.Clamp(typedOrSpunCount, MaxPlayerCountInput.Minimum, MaxPlayerCountInput.Maximum);
        ShowMaxPlayerCount(count);

        var data = openedFolder.Data;
        if (count == data.MaxPlayerCount)
            return;

        // The number of players comes first: a default match mode they cannot play switches to the one for them (odd: FFA).
        var matchMode = MatchMode.Find(data.DefaultMatchMode);
        var matchModeFitted = (matchMode == null) || matchMode.Fits(count);
        var before = new PlayerSettings(data.MaxPlayerCount, data.DefaultMatchMode);
        var after = new PlayerSettings(count, (matchModeFitted) ? data.DefaultMatchMode : MatchMode.ForPlayerCount(count).Name);

        ApplyPlayerSettings(data, after);
        history.Record(before, after, state => ApplyPlayerSettings(data, state));

        return;
    }

    /// <summary>
    /// Sets the map's number of players and default match mode (a change, or a state from the history), and shows them.
    /// Start points beyond the players are reserved to be removed.
    /// </summary>
    private void ApplyPlayerSettings(MapData data, PlayerSettings state)
    {
        data.MaxPlayerCount = state.MaxPlayerCount;
        data.DefaultMatchMode = state.DefaultMatchMode;
        ShowMaxPlayerCount(state.MaxPlayerCount);
        ShowMatchMode(data);
        ShowPoints(openedFolder!);

        return;
    }

    /// <summary>
    /// Sets the opened map's default match mode to the one chosen, and records it in the history. The same mode changes nothing.
    /// </summary>
    private void OnMatchModeChosen(MatchMode matchMode)
    {
        if (showingMatchMode || (openedFolder == null))
            return;

        var data = openedFolder.Data;
        if (MatchMode.Find(data.DefaultMatchMode) == matchMode)
            return;

        var before = data.DefaultMatchMode;
        data.DefaultMatchMode = matchMode.Name;
        history.Record(before, matchMode.Name, state => RestoreMatchMode(data, state));
        ShowMatchMode(data);

        return;
    }

    /// <summary>
    /// Restores the map's default match mode to the state (from the history), and shows it.
    /// </summary>
    private void RestoreMatchMode(MapData data, string state)
    {
        data.DefaultMatchMode = state;
        ShowMatchMode(data);

        return;
    }

    /// <summary>
    /// Shows the map's default match mode, without taking it as the user's change. Only the modes its players can play are enabled.
    /// </summary>
    private void ShowMatchMode(MapData data)
    {
        var selectedMode = MatchMode.Find(data.DefaultMatchMode);

        showingMatchMode = true;
        foreach (var (matchMode, matchModeInput) in matchModeInputs)
        {
            matchModeInput.IsChecked = (matchMode == selectedMode);
            matchModeInput.IsEnabled = matchMode.Fits(data.MaxPlayerCount);
        }
        showingMatchMode = false;

        return;
    }

    /// <summary>
    /// Shows the number of players in the input, without taking it as the user's change.
    /// The text is set too: a refused or same-valued typed text is not replaced by the input itself.
    /// </summary>
    private void ShowMaxPlayerCount(int count)
    {
        showingMaxPlayerCount = true;
        MaxPlayerCountInput.Value = count;
        MaxPlayerCountInput.Text = count.ToString(MaxPlayerCountInput.FormatString, MaxPlayerCountInput.NumberFormat);
        showingMaxPlayerCount = false;

        return;
    }

    /// <summary>
    /// A spin step (button or key) applies the rotation at once. Typing is applied on Enter or leaving the input instead:
    /// a spin leaves the formatted value as the text, while text being typed is not formatted yet.
    /// </summary>
    private void RotationInput_ValueChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        var typing = (RotationInput.Text != e.NewValue?.ToString(RotationInput.FormatString, RotationInput.NumberFormat));
        if (showingRotation || typing)
            return;

        CommitRotation();

        return;
    }

    /// <summary>
    /// Enter applies the rotation typed.
    /// </summary>
    private void RotationInput_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            CommitRotation();

        return;
    }

    /// <summary>
    /// Leaving the input applies the rotation typed.
    /// </summary>
    private void RotationInput_LostFocus(object? sender, RoutedEventArgs e)
    {
        CommitRotation();

        return;
    }

    /// <summary>
    /// Sets the opened map's rotation to the input's value, cycled into (-360, 360) degrees (e.g. 370 is 10), and records it in the history.
    /// The same rotation changes nothing. No value (e.g. the text cleared) shows the map's rotation again.
    /// </summary>
    private void CommitRotation()
    {
        if (openedFolder == null)
            return;

        var data = openedFolder.Data;
        var value = RotationInput.Value;
        var rotation = (value == null)
            ? data.Rotation
            : (float)(value.Value % 360);
        ShowRotation(rotation);
        if (rotation == data.Rotation)
            return;

        var before = data.Rotation;
        data.Rotation = rotation;
        history.Record(before, rotation, state => RestoreRotation(data, state));

        return;
    }

    /// <summary>
    /// Restores the map's rotation to the state (from the history), and shows it.
    /// </summary>
    private void RestoreRotation(MapData data, float state)
    {
        data.Rotation = state;
        ShowRotation(state);

        return;
    }

    /// <summary>
    /// Shows the rotation in the input, formatted, without taking it as the user's change.
    /// The text is set too: typed text of the same value (e.g. "10" for 10.0) is not formatted by the input itself.
    /// </summary>
    private void ShowRotation(float rotation)
    {
        showingRotation = true;
        RotationInput.Value = (decimal)rotation;
        RotationInput.Text = RotationInput.Value.Value.ToString(RotationInput.FormatString, RotationInput.NumberFormat);
        showingRotation = false;

        return;
    }

    /// <summary>
    /// Asks for a map folder and opens it. The picker starts in the folder holding the map opened last, or the executable's folder.
    /// </summary>
    private async void OpenFolderButton_Click(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select a map folder",
            AllowMultiple = false,
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(LastOpenedFolder.GetPickerStartPath()),
        });
        var directoryPath = (folders.Count == 0) ? null : folders[0].TryGetLocalPath();
        if (directoryPath == null)
            return;

        OpenFolder(directoryPath);

        return;
    }

    /// <summary>
    /// Loads the map folder, shows it, and remembers it as the folder opened last. On failure, the previously opened folder stays, and the error is shown.
    /// </summary>
    public void OpenFolder(string directoryPath)
    {
        var folder = default(MapFolder);
        try
        {
            folder = MapFolder.Load(directoryPath);
        }
        catch (Exception exception) // Missing file, broken JSON or image: any failure is shown, not fatal.
        {
            FolderPathText.Text = $"Failed to open '{directoryPath}': {exception.Message}";
            return;
        }

        openedFolder?.Dispose();
        openedFolder = folder;
        LastOpenedFolder.Save(directoryPath);

        Title = $"Map Data Editor - {Path.GetFileName(directoryPath)}";
        FolderPathText.Text = directoryPath;
        MinimapImage.Source = folder.Minimap;
        ClosePopups();
        history.Clear();
        ShowNames(folder.Data.Names);
        foreach (var nameInput in nameInputs)
            nameInput.IsEnabled = true;

        ShowGameMode(folder.Data.GameMode);
        GameModeInput.IsEnabled = true;
        ShowMaxPlayerCount(folder.Data.MaxPlayerCount);
        MaxPlayerCountInput.IsEnabled = true;
        ShowMatchMode(folder.Data);
        ShowRotation(folder.Data.Rotation);
        RotationInput.IsEnabled = true;

        ShowPoints(folder);

        return;
    }

    /// <summary>
    /// Shows a marker of each point of the folder, replacing the markers shown. Points reserved to be removed are half transparent.
    /// </summary>
    private void ShowPoints(MapFolder folder)
    {
        markerLayer.Reset(folder.Minimap);
        ShowStrategicPoints(folder.Data);
        ShowStartPoints(folder.Data);

        return;
    }

    /// <summary>
    /// Adds a marker of each strategic point, by its type. Points of an unknown type have no marker.
    /// </summary>
    private void ShowStrategicPoints(MapData data)
    {
        foreach (var strategicPoint in data.StrategicPoints)
        {
            var marker = StrategicPointMarker.Create(strategicPoint.Type);
            if (marker != null)
                markerLayer.Add(marker, strategicPoint, data.IsReserved(strategicPoint));
        }

        return;
    }

    /// <summary>
    /// Adds a marker of each start point, lettered A, B, C... in their order.
    /// </summary>
    private void ShowStartPoints(MapData data)
    {
        for (var index = 0; index < data.StartPoints.Count; index++)
            markerLayer.Add(StartMarker.Create(index), data.StartPoints[index], data.IsReserved(data.StartPoints[index]));

        return;
    }
}
