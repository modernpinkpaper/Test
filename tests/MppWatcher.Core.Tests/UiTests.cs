using MppWatcher.Core.Configuration;
using MppWatcher.Core.Events;
using MppWatcher.Core.Presentation;
using MppWatcher.Core.Ui;

namespace MppWatcher.Core.Tests;

public class UiCapturePolicyTests
{
    private readonly WatcherConfig _cfg = new();
    private UiCapturePolicy Policy => new(() => _cfg);

    private static UiElementInfo Edit(string name, string? value, string? id = null, bool password = false) => new()
    {
        ControlType = "Edit", Name = name, AutomationId = id, HasValuePattern = true, Value = value, IsPassword = password,
        ProcessName = "chrome", ApplicationName = "Google Chrome", WindowTitle = "Keepa - Google Chrome",
    };

    private static UiElementInfo Button(string? name, string type = "Button") => new()
    {
        ControlType = type, Name = name, ProcessName = "chrome", WindowTitle = "Etsy",
    };

    [Fact]
    public void Business_search_field_value_is_logged()
    {
        var d = Policy.EvaluateField(Edit("Search", "personalized stationery"));
        Assert.True(d.Log);
        Assert.True(d.IncludeValue);
        Assert.Equal("personalized stationery", d.Value);
    }

    [Fact]
    public void Sku_field_is_logged() => Assert.Equal("MA023", Policy.EvaluateField(Edit("SKU", "MA023")).Value);

    [Theory]
    [InlineData("Search", "hunter2", null, true)]          // marked password by Windows
    [InlineData("Password", "hunter2", null, false)]
    [InlineData("Enter the code we sent", "123456", "otp", false)]
    [InlineData("Card number", "4111 1111 1111 1111", null, false)]
    [InlineData("Notes", "4111 1111 1111 1111", null, false)] // value looks like a card
    [InlineData("CVV", "123", null, false)]
    public void Sensitive_fields_are_never_logged(string name, string value, string? id, bool password)
    {
        var d = Policy.EvaluateField(Edit(name, value, id, password));
        Assert.False(d.Log);
        Assert.True(d.IsSensitive);
        Assert.Null(d.Value);
    }

    [Fact]
    public void Long_or_multiline_values_are_logged_without_value()
    {
        _cfg.Collectors.UiAutomation.StoreLongText = false;
        var d = Policy.EvaluateField(Edit("Message", "Hi there,\nthanks for the order"));
        Assert.True(d.Log);
        Assert.False(d.IncludeValue);
        Assert.Null(d.Value);
        Assert.True(d.ValueLength > 10);
        Assert.False(Policy.EvaluateField(Edit("Description", new string('x', 300))).IncludeValue);
    }

    [Fact]
    public void Long_and_multiline_text_is_stored_in_full_when_store_long_text_is_on()
    {
        _cfg.Collectors.UiAutomation.StoreLongText = true;
        _cfg.Collectors.UiAutomation.LongTextMaxLength = 1000;

        var chat = Policy.EvaluateField(Edit("Type a message", "Hi there,\nthanks for the order.\nIt ships today"));
        Assert.True(chat.IncludeValue);
        Assert.Equal("Hi there,\nthanks for the order.\nIt ships today", chat.Value);

        var longText = string.Join(" ", Enumerable.Repeat("thank you for your order", 15)); // 374 characters, one line
        Assert.Equal(longText, Policy.EvaluateField(Edit("Description", longText)).Value);

        // Still a limit: beyond long_text_max_length only the length is kept.
        var tooLongText = string.Join(" ", Enumerable.Repeat("word", 250)); // 1249 characters
        var tooLong = Policy.EvaluateField(Edit("Description", tooLongText));
        Assert.True(tooLong.Log);
        Assert.False(tooLong.IncludeValue);
        Assert.Null(tooLong.Value);
        Assert.Equal(tooLongText.Length, tooLong.ValueLength);

        // Secrets stay out however long the limit is.
        Assert.False(Policy.EvaluateField(Edit("Password", "hunter2\nhunter2")).Log);
    }

    [Fact]
    public void Address_bar_value_is_sanitized()
    {
        var d = Policy.EvaluateField(Edit("Address and search bar", "sellercentral.amazon.com/inventory?sid=abc&sku=MA023"));
        Assert.Equal("https://sellercentral.amazon.com/inventory?sku=MA023", d.Value);
    }

    [Fact]
    public void Blocked_controls_apps_and_titles_are_refused()
    {
        _cfg.Privacy.BlockedControls.Add("*Customer note*");
        Assert.Equal("blocked control", Policy.EvaluateField(Edit("Customer note", "call me")).Reason);
        Assert.Equal("blocked application", Policy.EvaluateField(Edit("Search", "x") with { ProcessName = "KeePassXC" }).Reason);
        _cfg.Privacy.BlockedWindowTitles.Add("*Payroll*");
        Assert.Equal("blocked window title", Policy.EvaluateAction(Button("Save") with { WindowTitle = "Payroll - ADP" }).Reason);
        _cfg.Collectors.UiAutomation.IgnoreApplications.Add("game*");
        Assert.False(Policy.EvaluateAction(Button("Play") with { ProcessName = "game.exe" }).Log);
    }

    [Fact]
    public void Non_fields_and_hidden_values_are_skipped()
    {
        Assert.False(Policy.EvaluateField(Button("Save")).Log);
        Assert.False(Policy.EvaluateField(Edit("Search", null) with { HasValuePattern = false }).Log);
        Assert.False(Policy.EvaluateField(Edit("Search", "   ")).Log);
    }

    [Fact]
    public void Combo_box_selection_is_used_when_there_is_no_value()
    {
        var combo = new UiElementInfo { ControlType = "ComboBox", Name = "Date range", SelectedItems = "Last 30 days", ProcessName = "chrome" };
        Assert.Equal("Last 30 days", Policy.EvaluateField(combo).Value);
    }

    [Theory]
    [InlineData("Button", "Save", "button_clicked", true)]
    [InlineData("Button", "Publish listing", "button_clicked", true)]
    [InlineData("Hyperlink", "Inventory", "link_clicked", false)]
    [InlineData("TabItem", "Personalization", "tab_selected", false)]
    [InlineData("MenuItem", "Export As...", "menu_item_clicked", true)]
    [InlineData("CheckBox", "Gift wrap", "checkbox_toggled", false)]
    [InlineData("Button", "Address book", "button_clicked", false)] // "add" only as a whole word
    public void Actions_are_classified(string type, string name, string action, bool key)
    {
        var d = Policy.EvaluateAction(Button(name, type));
        Assert.True(d.Log);
        Assert.Equal(action, d.Action);
        Assert.Equal(key, d.IsKeyAction);
    }

    [Fact]
    public void Unnamed_or_non_actionable_controls_are_not_actions()
    {
        Assert.False(Policy.EvaluateAction(Button(null)).Log);
        Assert.False(Policy.EvaluateAction(Button("Panel", "Pane")).Log);
        Assert.False(Policy.EvaluateAction(Button("Show password")).Log);
    }

    [Fact]
    public void Switches_in_config_turn_capture_off()
    {
        _cfg.Collectors.UiAutomation.CaptureFieldValues = false;
        _cfg.Collectors.UiAutomation.CaptureActions = false;
        Assert.False(Policy.EvaluateField(Edit("Search", "x")).Log);
        Assert.False(Policy.EvaluateAction(Button("Save")).Log);
    }
}

public class FocusedFieldTrackerTests
{
    private readonly FocusedFieldTracker _t = new(() => TimeSpan.FromSeconds(4));
    private static UiElementInfo F(string id, string? value = "") => new() { ControlType = "Edit", Name = id, RuntimeId = id, Value = value };

    [Fact]
    public void Value_is_committed_when_focus_leaves()
    {
        Assert.Null(_t.OnFocus(F("search"), T.Start));
        _t.OnValue("personalized", T.Start.AddSeconds(1));
        _t.OnValue("personalized stationery", T.Start.AddSeconds(2));
        var c = _t.OnFocus(F("sku"), T.Start.AddSeconds(3))!;
        Assert.Equal("personalized stationery", c.Element.Value);
        Assert.Equal("focus_left", c.Trigger);
        Assert.Equal("search", c.Element.Name);
    }

    [Fact]
    public void Settled_value_is_committed_once_while_focus_stays()
    {
        _t.OnFocus(F("search"), T.Start);
        _t.OnValue("stationery", T.Start.AddSeconds(1));
        Assert.Null(_t.OnTick(T.Start.AddSeconds(3)));
        Assert.Equal("value_settled", _t.OnTick(T.Start.AddSeconds(5.5))!.Trigger);
        Assert.Null(_t.OnTick(T.Start.AddSeconds(9)));
        Assert.Null(_t.OnFocus(null, T.Start.AddSeconds(10))); // same value already committed

        _t.OnFocus(F("search2"), T.Start.AddSeconds(11));
        _t.OnValue("notebooks", T.Start.AddSeconds(12));
        Assert.NotNull(_t.OnTick(T.Start.AddSeconds(17)));
        _t.OnValue("notebooks gift", T.Start.AddSeconds(18)); // second search in the same box
        Assert.Equal("notebooks gift", _t.OnTick(T.Start.AddSeconds(23))!.Element.Value);
    }

    [Fact]
    public void Unchanged_or_emptied_fields_are_not_reported()
    {
        _t.OnFocus(F("search", "already there"), T.Start);
        Assert.Null(_t.OnFocus(null, T.Start.AddSeconds(2)));
        _t.OnFocus(F("search", "abc"), T.Start);
        _t.OnValue("", T.Start.AddSeconds(1));
        Assert.Null(_t.OnFocus(null, T.Start.AddSeconds(2)));
    }

    [Fact]
    public void Typed_text_is_reported_when_the_box_is_emptied_in_one_step()
    {
        // A chat message: typed, then Enter sends it and the box is empty right after.
        _t.OnFocus(F("Type a message"), T.Start);
        Assert.Null(_t.OnValue("on my way", T.Start.AddSeconds(1)));
        var c = _t.OnValue("", T.Start.AddSeconds(2))!;
        Assert.Equal("on my way", c.Element.Value);
        Assert.Equal("cleared", c.Trigger);
        Assert.True(c.Edited);
        Assert.Null(_t.OnTick(T.Start.AddSeconds(10))); // nothing more to say about the empty box

        // The same words sent again are a new message.
        Assert.Null(_t.OnValue("on my way", T.Start.AddSeconds(11)));
        Assert.Equal("on my way", _t.OnValue("", T.Start.AddSeconds(12))!.Element.Value);
        Assert.Null(_t.OnFocus(null, T.Start.AddSeconds(13)));
    }

    [Fact]
    public void Text_wiped_with_a_held_backspace_is_not_reported_as_sent()
    {
        _t.OnFocus(F("Type a message"), T.Start);
        _t.OnValue("never mind", T.Start.AddSeconds(1));
        Assert.Null(_t.OnValue("never", T.Start.AddSeconds(2)));    // Backspace held down ...
        Assert.Null(_t.OnValue("", T.Start.AddSeconds(2.2)));       // ... all the way to empty
        Assert.Null(_t.OnFocus(null, T.Start.AddSeconds(3)));
    }

    [Fact]
    public void A_message_sent_after_fixing_a_typo_is_still_reported()
    {
        _t.OnFocus(F("Type a message"), T.Start);
        _t.OnValue("see you at 33", T.Start.AddSeconds(1));
        _t.OnValue("see you at 3", T.Start.AddSeconds(2));           // one Backspace, then a pause
        var c = _t.OnValue("", T.Start.AddSeconds(3))!;              // Enter
        Assert.Equal("see you at 3", c.Element.Value);
        Assert.Equal("cleared", c.Trigger);
    }

    [Fact]
    public void Text_already_reported_is_not_repeated_when_the_box_empties()
    {
        _t.OnFocus(F("Type a message"), T.Start);
        _t.OnValue("hello", T.Start.AddSeconds(1));
        Assert.Equal("value_settled", _t.OnTick(T.Start.AddSeconds(6))!.Trigger);
        Assert.Null(_t.OnValue("", T.Start.AddSeconds(7)));          // sent: already in the log

        _t.OnValue("hello", T.Start.AddSeconds(8));                  // the same word again is a new message
        Assert.Equal("hello", _t.OnValue("", T.Start.AddSeconds(9))!.Element.Value);
    }

    [Fact]
    public void Emptying_a_prefilled_field_keeps_the_before_value_for_the_next_edit()
    {
        // An ads bid: 0.75 is there, the person deletes it and types 0.90.
        _t.OnFocus(F("Bid", "0.75"), T.Start);
        Assert.Null(_t.OnValue("", T.Start.AddSeconds(1)));          // not typed here, so not "sent"
        _t.OnValue("0.90", T.Start.AddSeconds(2));
        var c = _t.OnFocus(null, T.Start.AddSeconds(3))!;
        Assert.Equal("0.90", c.Element.Value);
        Assert.Equal("0.75", c.PreviousValue);
    }

    [Fact]
    public void Late_detected_focus_still_reports_a_value_typed_before_it_was_noticed()
    {
        // The person typed "notebooks" before the watcher noticed the field had focus.
        _t.OnFocus(F("search", "notebooks"), T.Start, initialValueKnown: false);
        var c = _t.OnTick(T.Start.AddSeconds(5))!;
        Assert.Equal("notebooks", c.Element.Value);
        Assert.False(c.Edited);
        Assert.Null(_t.OnTick(T.Start.AddSeconds(10))); // reported once
    }

    [Fact]
    public void Refocusing_the_same_element_is_ignored()
    {
        _t.OnFocus(F("search"), T.Start);
        _t.OnValue("abc", T.Start.AddSeconds(1));
        Assert.Null(_t.OnFocus(F("search"), T.Start.AddSeconds(2)));
        Assert.Equal("abc", _t.Flush()!.Element.Value);
    }
}

public class UiEventFactoryTests
{
    private static void Labelled(UiElementInfo e, string? label, string? source)
    {
        var (l, s) = UiEventFactory.FieldLabel(e);
        Assert.Equal(label, l);
        Assert.Equal(source, s);
    }

    [Fact]
    public void Field_event_has_structured_metadata()
    {
        var e = new UiElementInfo
        {
            ControlType = "Edit", Name = "Search", AutomationId = "searchInput", FrameworkId = "Chrome", ProcessName = "chrome",
            ApplicationName = "Google Chrome", WindowTitle = "Keepa", AncestorPath = new[] { "Group 'Product Finder'", "Document 'Keepa'" },
        };
        var ev = UiEventFactory.FieldValue(e, new UiFieldDecision(true, true, "personalized stationery", 23, false, "ok"), "focus_left", true, T.Start);
        Assert.Equal(EventTypes.UiFieldValue, ev.EventType);
        Assert.Equal("Google Chrome", ev.Application);
        Assert.Equal("personalized stationery", ev.Metadata["value"]!.GetValue<string>());
        Assert.Equal("Search", ev.Metadata["label"]!.GetValue<string>());
        Assert.Equal(2, ev.Metadata["context_path"]!.AsArray().Count);
        Assert.Equal("Google Chrome: field \"Search\" = \"personalized stationery\"", EventSummaryFormatter.Summarize(ev));
    }

    [Fact]
    public void A_field_with_its_own_name_keeps_it_and_has_no_label_source()
    {
        var e = new UiElementInfo { ControlType = "Edit", Name = "Search", AutomationId = "searchInput", NearbyText = "Something else", FieldIndex = 3, WindowTitle = "Keepa" };
        Labelled(e, "Search", null);
        var ev = UiEventFactory.FieldValue(e, new UiFieldDecision(true, true, "x", 1, false, "ok"), "focus_left", true, T.Start);
        Assert.Null(ev.Metadata["label_source"]);
        Labelled(e with { Name = "", LabeledBy = "Quantity" }, "Quantity", null);
    }

    [Fact]
    public void A_field_with_no_name_is_logged_under_the_caption_before_it()
    {
        var e = new UiElementInfo { ControlType = "Edit", AutomationId = "1", ClassName = "Edit", FrameworkId = "Win32", NearbyText = " Copies: ", FieldIndex = 1, WindowTitle = "MPP Print" };
        Labelled(e, "Copies", "text_before_field");
        var ev = UiEventFactory.FieldValue(e, new UiFieldDecision(true, true, "20", 2, false, "ok"), "focus_left", true, T.Start);
        Assert.Equal("Copies", ev.Metadata["label"]!.GetValue<string>());
        Assert.Equal("text_before_field", ev.Metadata["label_source"]!.GetValue<string>());
        Assert.Null(ev.Metadata["name"]);   // the field's own name stays empty: the label is how it is logged, not what it is called
    }

    [Fact]
    public void A_field_with_no_name_and_no_caption_is_logged_by_window_and_place()
    {
        // What an Adobe script window gives: an Edit with automation id "1" and nothing else.
        var e = new UiElementInfo { ControlType = "Edit", AutomationId = "1", ClassName = "Edit", FrameworkId = "Win32", FieldIndex = 1, WindowTitle = "MPP Print" };
        Labelled(e, "MPP Print: box 1", "position_in_window");
        Labelled(e with { FieldIndex = 2, NearbyText = "   " }, "MPP Print: box 2", "position_in_window");
        Labelled(e with { FieldIndex = 2, WindowTitle = null }, "box 2", "position_in_window");
        var ev = UiEventFactory.FieldValue(e with { ApplicationName = "InDesign" }, new UiFieldDecision(true, true, "20", 2, false, "ok"), "focus_left", false, T.Start);
        Assert.Equal("InDesign: field \"MPP Print: box 1\" = \"20\"", EventSummaryFormatter.Summarize(ev));

        var longTitle = new string('x', 90) + ".indd @ 100%";
        var (label, source) = UiEventFactory.FieldLabel(e with { WindowTitle = longTitle });
        Assert.Equal("position_in_window", source);
        Assert.EndsWith("…: box 1", label);
        Assert.True(label!.Length < 80);
    }

    [Theory]
    [InlineData("myo-table-sort-order", "myo-table-sort-order")]
    [InlineData("ucmSpApp:spPlacement", "ucmSpApp:spPlacement")]
    [InlineData("1", null)]
    [InlineData(":r21:", null)]
    [InlineData("input", null)]
    [InlineData("b2", null)]
    public void A_web_field_with_no_name_is_logged_under_its_id_when_that_reads_like_a_name(string id, string? expected)
    {
        var e = new UiElementInfo { ControlType = "ComboBox", AutomationId = id, FrameworkId = "Chrome" };
        Labelled(e, expected, expected is null ? null : "automation_id");
    }

    [Fact]
    public void A_field_nothing_is_known_about_has_no_label()
    {
        var ev = UiEventFactory.FieldValue(new UiElementInfo { ControlType = "Edit" }, new UiFieldDecision(true, true, "x", 1, false, "ok"), "focus_left", true, T.Start);
        Assert.Null(ev.Metadata["label"]);
        Assert.Null(ev.Metadata["label_source"]);
    }

    [Fact]
    public void Omitted_value_is_marked_and_absent()
    {
        var e = new UiElementInfo { ControlType = "Edit", Name = "Message", ProcessName = "chrome" };
        var ev = UiEventFactory.FieldValue(e, new UiFieldDecision(true, false, null, 540, false, "too long"), "focus_left", true, T.Start);
        Assert.Null(ev.Metadata["value"]);
        Assert.True(ev.Metadata["value_omitted"]!.GetValue<bool>());
        Assert.Contains("value not stored", EventSummaryFormatter.Summarize(ev));
    }

    [Fact]
    public void Action_event_reads_naturally()
    {
        var e = new UiElementInfo { ControlType = "Button", Name = "Save", ProcessName = "chrome", ApplicationName = "Google Chrome" };
        var ev = UiEventFactory.Action(e, new UiActionDecision(true, "button_clicked", "Save", true, "ok"), "click", T.Start);
        Assert.Equal("Google Chrome: button clicked \"Save\" ★", EventSummaryFormatter.Summarize(ev));
    }

    [Fact]
    public void Inspection_report_hides_sensitive_values()
    {
        var pw = new UiElementInfo { ControlType = "Edit", Name = "Password", HasValuePattern = true, Value = "hunter2", IsPassword = true, ProcessName = "chrome" };
        var policy = new UiCapturePolicy(() => new WatcherConfig());
        var report = UiEventFactory.InspectionReport(pw, policy.EvaluateField(pw), policy.EvaluateAction(pw));
        Assert.DoesNotContain("hunter2", report);
        Assert.Contains("Sensitive?", report);
        Assert.Contains("YES", report);
    }

    [Fact]
    public void Redaction_removes_ui_values_in_blocked_apps()
    {
        var cfg = new WatcherConfig();
        var e = new UiElementInfo { ControlType = "Edit", Name = "Search", ProcessName = "KeePass" };
        var ev = UiEventFactory.FieldValue(e, new UiFieldDecision(true, true, "secret thing", 12, false, "ok"), "focus_left", true, T.Start);
        var filtered = new MppWatcher.Core.Privacy.PrivacyFilter(() => cfg).Apply(ev)!;
        Assert.DoesNotContain("secret thing", EventJson.Serialize(filtered));
    }
}
