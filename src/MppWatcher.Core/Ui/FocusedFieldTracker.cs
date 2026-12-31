namespace MppWatcher.Core.Ui;

/// <param name="Edited">True when the value was seen changing; false when focus was noticed late and the starting value is unknown.</param>
/// <param name="PreviousValue">The value before the edit (for before→after), or null when it is unknown or unchanged.</param>
public sealed record FieldCommit(UiElementInfo Element, string Trigger, bool Edited, string? PreviousValue = null);

/// <summary>
/// Decides when a text field's value is "finished" — without keystrokes. The Windows layer
/// reports which field has focus and re-reads its value a few times per second.
/// A value is committed when the user leaves the field (focus_left), when a changed
/// value stays the same for a few seconds while the field keeps focus (value_settled,
/// e.g. a search typed and submitted with Enter), or when typed text is emptied in one
/// step (cleared, e.g. a chat message sent with Enter: the box is empty right after, so
/// the text would otherwise be lost). Unchanged fields are not reported.
/// </summary>
public sealed class FocusedFieldTracker
{
    /// <summary>Trigger name for text that was in the box just before the box was emptied.</summary>
    public const string ClearedTrigger = "cleared";

    /// <summary>
    /// A box emptied this soon after characters were removed from its end is somebody holding
    /// Backspace, not a message being sent: the leftover letters are not reported.
    /// </summary>
    public static readonly TimeSpan HeldDeleteWindow = TimeSpan.FromMilliseconds(400);

    private readonly Func<TimeSpan> _settle;
    private UiElementInfo? _field;
    private string? _initial, _last, _lastCommitted;
    private bool _initialKnown = true;
    private DateTimeOffset _lastChange;
    private DateTimeOffset? _lastTrim; // when characters were last removed from the end of the text

    public FocusedFieldTracker(Func<TimeSpan> settle) => _settle = settle;

    public UiElementInfo? Current => _field;

    /// <summary>When the value of the focused field last changed (used to re-read faster while somebody is typing).</summary>
    public DateTimeOffset LastChange => _lastChange;

    /// <summary>Focus moved. <paramref name="field"/> is the new field, or null if focus went to something that is not a tracked field.</summary>
    /// <param name="initialValueKnown">
    /// False when the focus was only noticed after the fact (Windows did not announce it): the person may
    /// already have typed, so the first value read is not treated as the starting value.
    /// </param>
    public FieldCommit? OnFocus(UiElementInfo? field, DateTimeOffset now, bool initialValueKnown = true)
    {
        if (field is not null && _field is not null && field.RuntimeId is not null && field.RuntimeId == _field.RuntimeId) return null;
        var commit = Commit("focus_left");
        _field = field;
        _initialKnown = initialValueKnown;
        _last = field?.Value;
        _initial = initialValueKnown ? _last : null;
        _lastCommitted = null;
        _lastChange = now;
        _lastTrim = null;
        return commit;
    }

    /// <summary>
    /// Latest value read from the focused field. Returns a commit when typed text was just emptied in one
    /// step (a chat message sent, a search box that clears itself): that text is finished and is gone from
    /// the box, so it is reported now.
    /// </summary>
    public FieldCommit? OnValue(string? value, DateTimeOffset now)
    {
        if (_field is null || value == _last) return null;

        FieldCommit? cleared = null;
        if (string.IsNullOrWhiteSpace(value) && !string.IsNullOrWhiteSpace(_last))
        {
            var holdingDelete = _lastTrim is { } trimmedAt && now - trimmedAt < HeldDeleteWindow;
            if (!holdingDelete && _last!.Trim().Length >= 2) cleared = Commit(ClearedTrigger);
            // The box no longer holds what was reported: the same words typed again are a new entry.
            if (_last == _lastCommitted) _lastCommitted = null;
        }

        // Characters removed from the end (Backspace) — remembered so a held Backspace is not mistaken for "sent".
        var trimmed = !string.IsNullOrEmpty(_last) && !string.IsNullOrEmpty(value)
            && value!.Length < _last!.Length && _last.StartsWith(value, StringComparison.Ordinal);
        _lastTrim = trimmed ? now : null;

        _last = value;
        _lastChange = now;
        if (cleared is not null)
        {
            // The box starts again from empty: the next message is judged on its own.
            _initial = value;
            _initialKnown = true;
        }
        return cleared;
    }

    /// <summary>Call regularly; returns a commit when a changed value has settled.</summary>
    public FieldCommit? OnTick(DateTimeOffset now)
    {
        if (_field is null || now - _lastChange < _settle()) return null;
        return Commit("value_settled");
    }

    /// <summary>The field disappeared or the collector stops: commit what we have.</summary>
    public FieldCommit? Flush()
    {
        var c = Commit("focus_left");
        _field = null;
        return c;
    }

    private FieldCommit? Commit(string trigger)
    {
        if (_field is null) return null;
        if (_last == _initial || _last == _lastCommitted || string.IsNullOrWhiteSpace(_last)) return null;
        _lastCommitted = _last;
        var previous = _initialKnown && _initial != _last ? _initial : null; // before→after, when we know the start
        return new FieldCommit(_field with { Value = _last }, trigger, Edited: _initialKnown, PreviousValue: previous);
    }
}
