using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using MppWatcher.Core.Ui;
using MppWatcher.Windows.Interop;

namespace MppWatcher.Windows.Ui;

/// <summary>Outcome of re-reading the value of a field.</summary>
public enum FieldRead
{
    /// <summary>The value was read (it may be null or empty).</summary>
    Value,
    /// <summary>The application did not answer in time; try again on the next poll.</summary>
    Busy,
    /// <summary>The element can no longer be read (closed, replaced, access denied): stop tracking it.</summary>
    Gone,
}

/// <summary>
/// Thin, defensive wrapper around Windows UI Automation (UIA 3, COM).
/// Every call can fail (element gone, app busy): failures return null instead of throwing.
/// Use from a background (MTA) thread, never from a UI thread of this process.
/// </summary>
public sealed class UiaClient
{
    private const int PatternInvoke = 10000, PatternSelection = 10001, PatternValue = 10002, PatternExpandCollapse = 10005,
        PatternSelectionItem = 10010, PatternText = 10014, PatternToggle = 10015, PatternLegacy = 10018;

    private static readonly (int Id, string Name)[] PatternNames =
    {
        (PatternInvoke, "Invoke"), (PatternValue, "Value"), (PatternToggle, "Toggle"), (PatternSelection, "Selection"),
        (PatternSelectionItem, "SelectionItem"), (PatternExpandCollapse, "ExpandCollapse"), (PatternText, "Text"), (PatternLegacy, "LegacyIAccessible"),
    };

    private static readonly Dictionary<int, string> ControlTypes = new()
    {
        [50000] = "Button", [50001] = "Calendar", [50002] = "CheckBox", [50003] = "ComboBox", [50004] = "Edit", [50005] = "Hyperlink",
        [50006] = "Image", [50007] = "ListItem", [50008] = "List", [50009] = "Menu", [50010] = "MenuBar", [50011] = "MenuItem",
        [50012] = "ProgressBar", [50013] = "RadioButton", [50014] = "ScrollBar", [50015] = "Slider", [50016] = "Spinner",
        [50017] = "StatusBar", [50018] = "Tab", [50019] = "TabItem", [50020] = "Text", [50021] = "ToolBar", [50022] = "ToolTip",
        [50023] = "Tree", [50024] = "TreeItem", [50025] = "Custom", [50026] = "Group", [50027] = "Thumb", [50028] = "DataGrid",
        [50029] = "DataItem", [50030] = "Document", [50031] = "SplitButton", [50032] = "Window", [50033] = "Pane", [50034] = "Header",
        [50035] = "HeaderItem", [50036] = "Table", [50037] = "TitleBar", [50038] = "Separator", [50039] = "SemanticZoom", [50040] = "AppBar",
    };

    private readonly IUIAutomation2 _uia;
    private readonly IUIAutomationTreeWalker _walker;
    private readonly ProcessInfoCache _processes;
    private long _lastCallTick = Environment.TickCount64;

    /// <summary>
    /// When a UI Automation call last started or returned (Environment.TickCount64). Calls give up after
    /// 2 s, so a client whose calls keep returning — even with errors or timeouts — is slow, not frozen.
    /// </summary>
    internal long LastCallTick => Volatile.Read(ref _lastCallTick);

    private void Touch() => Volatile.Write(ref _lastCallTick, Environment.TickCount64);

    /// <summary>Why the last <see cref="TryReadValue"/> did not return a value (error type, code and text; never a field value).</summary>
    internal string? LastReadFailure { get; private set; }

    private static string Describe(Exception e) => $"{e.GetType().Name} 0x{e.HResult:X8}: {e.Message}";

    public UiaClient() : this(new ProcessInfoCache()) { }

    internal UiaClient(ProcessInfoCache processes)
    {
        _processes = processes;
        _uia = (IUIAutomation2)new CUIAutomation8();
        // Do not hang on a frozen application.
        _uia.ConnectionTimeout = 2000;
        _uia.TransactionTimeout = 2000;
        _walker = _uia.ControlViewWalker;
    }

    internal IUIAutomation2 Automation => _uia;

    public static string ControlTypeName(int id) => ControlTypes.TryGetValue(id, out var n) ? n : "Unknown(" + id + ")";

    public IUIAutomationElement? ElementFromPoint(int x, int y) => Try(() => _uia.ElementFromPoint(new tagPOINT { x = x, y = y }));

    public IUIAutomationElement? FocusedElement() => Try(() => _uia.GetFocusedElement());

    public int ProcessIdOf(IUIAutomationElement el) => Try(() => el.CurrentProcessId);

    public string ControlTypeOf(IUIAutomationElement el) => ControlTypeName(Try(() => el.CurrentControlType));

    /// <summary>Just enough to decide whether a field may be read: type, name, id, password flag (4 calls).</summary>
    public UiElementInfo QuickIdentity(IUIAutomationElement el) => new()
    {
        ControlType = ControlTypeName(Try(() => el.CurrentControlType)),
        Name = Try(() => el.CurrentName),
        AutomationId = Try(() => el.CurrentAutomationId),
        IsPassword = Try(() => el.CurrentIsPassword) != 0,
    };

    public string? RuntimeIdOf(IUIAutomationElement el) => Try(() => string.Join(".", el.GetRuntimeId()));

    /// <summary>Walks up from e.g. the text inside a button to the button itself.</summary>
    public IUIAutomationElement? FindActionable(IUIAutomationElement el, int maxLevelsUp = 3)
    {
        var current = el;
        for (var i = 0; i <= maxLevelsUp && current is not null; i++)
        {
            if (UiCapturePolicy.IsActionable(ControlTypeOf(current))) return current;
            current = Try(() => _walker.GetParentElement(current));
        }
        return null;
    }

    /// <summary>
    /// Reads an element. The value is only read when <paramref name="readValue"/> is true, and
    /// never for password fields — the secret is not even fetched.
    /// </summary>
    public UiElementInfo Read(IUIAutomationElement el, bool readValue, bool detailed, IntPtr topWindow)
    {
        var controlType = ControlTypeName(Try(() => el.CurrentControlType));
        var pid = Try(() => el.CurrentProcessId);
        var proc = pid != 0 ? _processes.Get(pid) : null;
        var isPassword = Try(() => el.CurrentIsPassword) != 0;

        var valuePattern = Try(() => el.GetCurrentPattern(PatternValue) as IUIAutomationValuePattern);
        string? value = null;
        var readOnly = false;
        if (valuePattern is not null)
        {
            readOnly = Try(() => valuePattern.CurrentIsReadOnly) != 0;
            if (readValue && !isPassword) value = Try(() => valuePattern.CurrentValue);
        }

        string? toggle = null;
        if (controlType is "CheckBox" or "RadioButton" or "Button" or "MenuItem")
        {
            var tp = Try(() => el.GetCurrentPattern(PatternToggle) as IUIAutomationTogglePattern);
            if (tp is not null) toggle = Try(() => tp.CurrentToggleState) switch { ToggleState.ToggleState_On => "On", ToggleState.ToggleState_Off => "Off", _ => "Indeterminate" };
            if (controlType == "RadioButton")
            {
                var sel = Try(() => el.GetCurrentPattern(PatternSelectionItem) as IUIAutomationSelectionItemPattern);
                if (sel is not null) toggle = Try(() => sel.CurrentIsSelected) != 0 ? "Selected" : "Not selected";
            }
        }

        string? selected = null;
        if (readValue && !isPassword && controlType is "ComboBox" or "List" or "Tab")
        {
            var sp = Try(() => el.GetCurrentPattern(PatternSelection) as IUIAutomationSelectionPattern);
            var arr = sp is null ? null : Try(() => sp.GetCurrentSelection());
            if (arr is not null)
            {
                var names = new List<string>();
                for (var i = 0; i < Math.Min(Try(() => arr.Length), 10); i++)
                {
                    var n = Try(() => arr.GetElement(i).CurrentName);
                    if (!string.IsNullOrWhiteSpace(n)) names.Add(n);
                }
                if (names.Count > 0) selected = string.Join(", ", names);
            }
        }

        var ownName = Try(() => el.CurrentName);
        var labeledBy = Try(() => el.CurrentLabeledBy?.CurrentName);
        string? nearbyText = null;
        var fieldIndex = 0;
        if (UiCapturePolicy.FieldControlTypes.Contains(controlType) && string.IsNullOrWhiteSpace(ownName) && string.IsNullOrWhiteSpace(labeledBy))
            (nearbyText, fieldIndex) = Surroundings(el);

        var patterns = new List<string>();
        if (detailed)
            foreach (var (id, name) in PatternNames)
                if (Try(() => el.GetCurrentPattern(id)) is not null) patterns.Add(name);

        return new UiElementInfo
        {
            ControlType = controlType,
            LocalizedControlType = detailed ? Try(() => el.CurrentLocalizedControlType) : null,
            Name = ownName,
            AutomationId = Try(() => el.CurrentAutomationId),
            ClassName = Try(() => el.CurrentClassName),
            FrameworkId = Try(() => el.CurrentFrameworkId),
            HelpText = Try(() => el.CurrentHelpText),
            LabeledBy = labeledBy,
            NearbyText = nearbyText,
            FieldIndex = fieldIndex,
            AriaRole = detailed ? Try(() => el.CurrentAriaRole) : null,
            IsPassword = isPassword,
            IsEnabled = Try(() => el.CurrentIsEnabled) != 0,
            IsOffscreen = Try(() => el.CurrentIsOffscreen) != 0,
            HasKeyboardFocus = Try(() => el.CurrentHasKeyboardFocus) != 0,
            HasValuePattern = valuePattern is not null,
            Value = value,
            IsReadOnly = readOnly,
            ToggleState = toggle,
            SelectedItems = selected,
            Patterns = patterns,
            AncestorPath = Ancestors(el),
            ProcessId = pid,
            ProcessName = proc?.Name,
            ApplicationName = proc?.ApplicationName ?? proc?.Name,
            WindowTitle = topWindow == IntPtr.Zero ? null : NativeMethods.GetWindowTitle(topWindow),
            RuntimeId = Try(() => string.Join(".", el.GetRuntimeId())),
        };
    }

    /// <summary>
    /// For a field that Windows gives no name: the caption right before it, and its place among the fields
    /// around it. Old Win32 dialogs and Adobe's script windows do not tie a caption to its box, and the box
    /// often sits alone inside an unnamed wrapper — then the wrapper's neighbours are looked at instead.
    /// Bounded in steps and in time (a slow application costs at most <c>BudgetMs</c>); index 0 = not found out.
    /// </summary>
    private (string? Text, int Index) Surroundings(IUIAutomationElement field)
    {
        const int BudgetMs = 400;
        var deadline = Environment.TickCount64 + BudgetMs;
        var found = LookAround(field, deadline, out var isolated);
        if (!isolated) return found;

        // An element handed over with a focus notice sometimes cannot be walked from at all (no parent, no
        // neighbours). The same box asked for by its window handle can.
        var hwnd = Try(() => field.CurrentNativeWindowHandle);
        var again = hwnd == IntPtr.Zero ? null : Try(() => _uia.ElementFromHandle(hwnd));
        return again is null ? found : LookAround(again, deadline, out _);
    }

    /// <param name="isolated">True when the tree around the element could not be seen at all: no neighbours and no parent.</param>
    private (string? Text, int Index) LookAround(IUIAutomationElement field, long deadline, out bool isolated)
    {
        const int TextType = 50020, WindowType = 50032, MaxSiblings = 24, MaxLevels = 3;
        bool InBudget() => Environment.TickCount64 < deadline;
        isolated = false;

        string? text = null;
        IUIAutomationElement? node = field;
        for (var level = 0; level < MaxLevels && node is not null; level++)
        {
            var current = node;
            var type = Try(() => current.CurrentControlType);
            if (type == 0) return (Caption(text), 0);          // could not even be read
            if (type == WindowType) break;
            var cls = Try(() => current.CurrentClassName);

            var sameBefore = 0;
            var neighbours = 0;
            IUIAutomationElement? sibling = current;
            for (var i = 0; i < MaxSiblings; i++)
            {
                if (!InBudget()) return (Caption(text), 0);
                var later = sibling;
                sibling = Try(() => _walker.GetPreviousSiblingElement(later));
                if (sibling is null) break;
                neighbours++;
                var s = sibling;
                var siblingType = Try(() => s.CurrentControlType);
                if (siblingType == TextType)
                {
                    // The caption is the text right before the box (or right before its wrapper) — not text
                    // further away, which belongs to something else.
                    if (text is null && neighbours == 1) text = Try(() => s.CurrentName);
                }
                else if (siblingType == type && string.Equals(Try(() => s.CurrentClassName), cls, StringComparison.Ordinal))
                {
                    sameBefore++;
                }
            }
            if (neighbours == 0 && Try(() => _walker.GetNextSiblingElement(current)) is not null) neighbours++;
            if (neighbours > 0) return (Caption(text), sameBefore + 1);

            if (!InBudget()) return (Caption(text), 0);
            node = Try(() => _walker.GetParentElement(current));   // alone in a wrapper: look around the wrapper
            if (node is null && level == 0) isolated = true;
        }
        return (Caption(text), 1);   // the only box in its window
    }

    private static string? Caption(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    /// <summary>
    /// Re-reads only the value (cheap; used while a field has focus). Never throws:
    /// <see cref="FieldRead.Gone"/> means the element can no longer be read and the caller must let go of it;
    /// <see cref="FieldRead.Busy"/> means the application did not answer in time and may answer next time.
    /// </summary>
    public FieldRead TryReadValue(IUIAutomationElement el, out string? value)
    {
        value = null;
        Touch();
        try
        {
            if (el.CurrentIsPassword != 0) return FieldRead.Value;
            var vp = el.GetCurrentPattern(PatternValue) as IUIAutomationValuePattern;
            if (vp is not null)
            {
                value = vp.CurrentValue;
                return FieldRead.Value;
            }
            var sp = el.GetCurrentPattern(PatternSelection) as IUIAutomationSelectionPattern;
            var arr = sp?.GetCurrentSelection();
            value = arr is { Length: > 0 } ? arr.GetElement(0).CurrentName : null;
            return FieldRead.Value;
        }
        catch (TimeoutException e)
        {
            LastReadFailure = Describe(e);
            return FieldRead.Busy;
        }
        catch (Exception e) when (IsElementFailure(e))
        {
            LastReadFailure = Describe(e);
            // Not only "element not available" (COMException): a box inside a dialog that has just closed
            // answers "Access is denied" (UnauthorizedAccessException). Treating that as anything but "gone"
            // left the dead box tracked for ever, and no field value was logged again until a restart.
            return FieldRead.Gone;
        }
        finally
        {
            Touch();
        }
    }

    /// <summary>Re-reads only the value. Never throws; <paramref name="gone"/> is set when the element could not be read.</summary>
    public string? ReadValue(IUIAutomationElement el, out bool gone)
    {
        gone = TryReadValue(el, out var value) != FieldRead.Value;
        return value;
    }

    /// <summary>
    /// Failures that mean "this element cannot be read", whatever error Windows chose to report:
    /// gone, access denied, wrong interface, timed out, not supported. Only a request to stop is passed on.
    /// </summary>
    internal static bool IsElementFailure(Exception e) => e is not OperationCanceledException and not ThreadInterruptedException;

    /// <summary>Meaningful ancestors (named, or documents/windows), closest first, max 4.</summary>
    private IReadOnlyList<string> Ancestors(IUIAutomationElement el)
    {
        var list = new List<string>();
        var current = el;
        for (var depth = 0; depth < 10 && list.Count < 4; depth++)
        {
            current = Try(() => _walker.GetParentElement(current));
            if (current is null) break;
            var type = ControlTypeName(Try(() => current.CurrentControlType));
            var name = Try(() => current.CurrentName);
            if (!string.IsNullOrWhiteSpace(name) || type is "Document" or "Dialog")
                list.Add(UiEventFactory.Describe(type, name));
            if (type == "Window") break;
        }
        return list;
    }

    private T? Try<T>(Func<T> f)
    {
        Touch();
        try { return f(); }
        catch (Exception e) when (IsElementFailure(e)) { return default; }
        finally { Touch(); }
    }
}
