namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The changes made to the map data, undone and redone in order.
/// Each record holds the changed element's state before and after the change: undoing applies the state before,
/// redoing the state after. Nothing is calculated in reverse.
/// </summary>
public sealed class History
{
    private interface IRecord
    {
        void Undo();
        void Redo();
    }

    /// <summary>
    /// A change of an element: its state before and after, and how a state is applied to the element.
    /// </summary>
    private sealed record Change<T>(T Before, T After, Action<T> Apply) : IRecord
    {
        public void Undo() => Apply(Before);
        public void Redo() => Apply(After);
    }

    private readonly Stack<IRecord> undoRecords = new Stack<IRecord>();
    private readonly Stack<IRecord> redoRecords = new Stack<IRecord>();

    private IRecord? savedRecord; // The last change applied when the data was saved (or opened); null if none was.

    /// <summary> Raised when the records change: recorded, undone, redone, saved or cleared. </summary>
    public event Action? Changed;

    public bool CanUndo => (undoRecords.Count > 0);
    public bool CanRedo => (redoRecords.Count > 0);

    /// <summary>
    /// Whether the data differs from its saved state: the last change applied is not the one applied when it was saved.
    /// Undoing or redoing back to that change makes it the saved state again; a saved state undone past and replaced by
    /// another change can no longer be reached, so the data differs until it is saved again.
    /// </summary>
    public bool HasChanges => (CurrentRecord != savedRecord);

    private IRecord? CurrentRecord => undoRecords.TryPeek(out var record) ? record : null;

    /// <summary>
    /// Records a change already applied. The changes undone before it can no longer be redone.
    /// </summary>
    public void Record<T>(T before, T after, Action<T> apply)
    {
        undoRecords.Push(new Change<T>(before, after, apply));
        redoRecords.Clear();
        Changed?.Invoke();

        return;
    }

    /// <summary>
    /// Restores the state before the last change. Does nothing if there is none.
    /// </summary>
    public void Undo()
    {
        if (!undoRecords.TryPop(out var record))
            return;

        record.Undo();
        redoRecords.Push(record);
        Changed?.Invoke();

        return;
    }

    /// <summary>
    /// Applies again the last change undone. Does nothing if there is none.
    /// </summary>
    public void Redo()
    {
        if (!redoRecords.TryPop(out var record))
            return;

        record.Redo();
        undoRecords.Push(record);
        Changed?.Invoke();

        return;
    }

    /// <summary>
    /// Takes the current state as the saved one.
    /// </summary>
    public void MarkSaved()
    {
        savedRecord = CurrentRecord;
        Changed?.Invoke();

        return;
    }

    /// <summary>
    /// Forgets every change, e.g. when another map is opened. The state then is the saved one.
    /// </summary>
    public void Clear()
    {
        undoRecords.Clear();
        redoRecords.Clear();
        savedRecord = null;
        Changed?.Invoke();

        return;
    }
}
