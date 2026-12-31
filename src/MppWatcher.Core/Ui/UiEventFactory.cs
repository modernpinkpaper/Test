using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MppWatcher.Core.Events;

namespace MppWatcher.Core.Ui;

/// <summary>Builds ui_field_value / ui_action events from an element and a policy decision.</summary>
public static class UiEventFactory
{
    public const string CollectorName = "ui_automation";
    public const string CollectorVersion = "1.2.0";

    public static WatchEvent FieldValue(UiElementInfo e, UiFieldDecision d, string trigger, bool edited, DateTimeOffset at,
        string? previousValue = null, string? inputSource = null)
    {
        var ev = Base(EventTypes.UiFieldValue, e, at);
        var m = ev.Metadata;
        var (label, labelSource) = FieldLabel(e);
        m["label"] = label;
        if (labelSource is not null) m["label_source"] = labelSource; // absent = the field's own name or label
        if (d.IncludeValue)
        {
            m["value"] = d.Value;
            // Before→after (e.g. an ads bid changed from 0.75 to 0.90). Only when the value itself is logged.
            if (previousValue is not null && previousValue != d.Value) m["previous_value"] = previousValue;
        }
        else
        {
            m["value_omitted"] = true;
            m["value_omitted_reason"] = d.Reason;
        }
        m["value_length"] = d.ValueLength;
        m["trigger"] = trigger;         // focus_left | value_settled | cleared
        m["edited"] = edited;
        // Who filled it: "human" (there was keyboard/mouse input as it changed) vs "likely_automated"
        // (the value changed with no input just before — e.g. a script/AI filled the field).
        if (inputSource is not null) m["input_source"] = inputSource;
        if (!edited) m["focus_detected_late"] = true; // Windows did not announce the focus; value may have been there before
        ev.DedupFingerprint = $"{e.ProcessName}|{e.AutomationId}|{e.Name}|{d.Value}";
        return ev;
    }

    // A web page id worth showing as a name: "myo-table-sort-order", not "1", ":r21:" or "input".
    private static readonly Regex MeaningfulId = new(@"^[A-Za-z][A-Za-z0-9_.:\-]{4,79}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> GenericIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "input", "select", "textarea", "textbox", "field", "value", "search", "combobox", "editor",
    };

    /// <summary>
    /// The name a field is logged under, and where that name came from. Its own name or label when it has
    /// one (source null). Many boxes have none — old Win32 dialogs, Adobe script windows, some web forms —
    /// and a value with no name cannot be told from the next one, so in that order:
    ///   "text_before_field"  the caption shown right before the box;
    ///   "automation_id"      the id the page or program gave it, when it reads like a name;
    ///   "position_in_window" the window and the box's place among the boxes around it ("MPP Print: box 1").
    /// </summary>
    public static (string? Label, string? Source) FieldLabel(UiElementInfo e)
    {
        var own = UiCapturePolicy.CleanName(e.LabeledBy) ?? UiCapturePolicy.CleanName(e.Name);
        if (own is not null) return (own, null);

        var near = UiCapturePolicy.CleanName(e.NearbyText)?.TrimEnd(':', ' ');
        if (!string.IsNullOrEmpty(near)) return (near, "text_before_field");

        if (e.AutomationId is { } id && MeaningfulId.IsMatch(id) && !GenericIds.Contains(id)) return (id, "automation_id");

        if (e.FieldIndex > 0)
        {
            var box = "box " + e.FieldIndex;
            var window = UiCapturePolicy.CleanName(e.WindowTitle);
            return (window is null ? box : Short(window, 60) + ": " + box, "position_in_window");
        }
        return (null, null);
    }

    public static WatchEvent Action(UiElementInfo e, UiActionDecision d, string trigger, DateTimeOffset at)
    {
        var ev = Base(EventTypes.UiAction, e, at);
        var m = ev.Metadata;
        m["action"] = d.Action;
        m["control_name"] = d.ControlName;
        m["is_key_action"] = d.IsKeyAction;
        if (e.ToggleState is not null) m["state_after"] = e.ToggleState;
        m["trigger"] = trigger;         // click
        return ev;
    }

    private static WatchEvent Base(string type, UiElementInfo e, DateTimeOffset at)
    {
        var ev = new WatchEvent
        {
            EventType = type,
            TimestampUtc = at,
            Collector = CollectorName,
            CollectorVersion = CollectorVersion,
            Application = string.IsNullOrWhiteSpace(e.ApplicationName) ? e.ProcessName : e.ApplicationName,
            ProcessName = e.ProcessName,
            ProcessId = e.ProcessId == 0 ? null : e.ProcessId,
            WindowTitle = e.WindowTitle,
        };
        var m = ev.Metadata;
        m["control_type"] = e.ControlType;
        m["name"] = UiCapturePolicy.CleanName(e.Name);
        if (!string.IsNullOrEmpty(e.AutomationId)) m["automation_id"] = Short(e.AutomationId, 120);
        if (!string.IsNullOrEmpty(e.ClassName)) m["class_name"] = Short(e.ClassName, 80);
        if (!string.IsNullOrEmpty(e.FrameworkId)) m["framework"] = e.FrameworkId;
        if (e.AncestorPath.Count > 0) m["context_path"] = new JsonArray(e.AncestorPath.Select(a => (JsonNode)JsonValue.Create(a)!).ToArray());
        return ev;
    }

    /// <summary>"Group 'Personalization'" style description used in ancestor paths.</summary>
    public static string Describe(string controlType, string? name) =>
        string.IsNullOrWhiteSpace(name) ? controlType : $"{controlType} '{Short(UiCapturePolicy.CleanName(name)!, 50)}'";

    private static string Short(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    /// <summary>
    /// Human-readable report for the diagnostic inspector: what Windows exposes about the
    /// element and what MT Log would do with it. Sensitive values are never shown.
    /// </summary>
    public static string InspectionReport(UiElementInfo e, UiFieldDecision field, UiActionDecision action)
    {
        var sb = new StringBuilder();
        void Line(string k, object? v) => sb.Append(k.PadRight(22)).AppendLine(v?.ToString() ?? "");
        Line("Application", $"{e.ApplicationName} ({e.ProcessName}, pid {e.ProcessId})");
        Line("Window", e.WindowTitle);
        sb.AppendLine();
        Line("Control type", e.ControlType + (e.LocalizedControlType is { } l && !l.Equals(e.ControlType, StringComparison.OrdinalIgnoreCase) ? $"  ({l})" : ""));
        Line("Accessible name", e.Name);
        Line("Label (labeled-by)", e.LabeledBy);
        var (loggedAs, loggedFrom) = FieldLabel(e);
        if (loggedFrom is not null) Line("Logged as", $"{loggedAs}  (from {loggedFrom})");
        Line("Automation ID", e.AutomationId);
        Line("Class name", e.ClassName);
        Line("Framework", e.FrameworkId);
        Line("ARIA role", e.AriaRole);
        Line("Help text", e.HelpText);
        Line("Patterns", string.Join(", ", e.Patterns));
        Line("Is password", e.IsPassword);
        Line("Enabled / focused", $"{e.IsEnabled} / {e.HasKeyboardFocus}");
        if (e.ToggleState is not null) Line("Toggle state", e.ToggleState);
        if (!string.IsNullOrEmpty(e.SelectedItems)) Line("Selected", field.IsSensitive ? "(hidden: sensitive)" : e.SelectedItems);
        Line("Value", !e.HasValuePattern ? "(no value exposed)" : field.IsSensitive ? "(hidden: sensitive)" : Short(e.Value ?? "", 300));
        Line("Context", string.Join("  ›  ", e.AncestorPath));
        sb.AppendLine();
        Line("Sensitive?", field.IsSensitive ? "YES — " + field.Reason : "no");
        Line("Log field value?", field.Log ? (field.IncludeValue ? $"YES — value \"{field.Value}\"" : "YES, without value — " + field.Reason) : "no — " + field.Reason);
        Line("Log as action?", action.Log ? $"YES — {action.Action} \"{action.ControlName}\"{(action.IsKeyAction ? " (key action)" : "")}" : "no — " + action.Reason);
        return sb.ToString();
    }
}
