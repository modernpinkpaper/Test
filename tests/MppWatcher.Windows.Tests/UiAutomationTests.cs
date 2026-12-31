using System.Diagnostics;
using Interop.UIAutomationClient;
using MppWatcher.Core.Collectors;
using MppWatcher.Core.Configuration;
using MppWatcher.Core.Diagnostics;
using MppWatcher.Core.Events;
using MppWatcher.Core.Ui;
using MppWatcher.Windows.Ui;
using Xunit.Abstractions;

namespace MppWatcher.Windows.Tests;

/// <summary>Phase 2: the UI Automation collector against real controls, typed into like an employee would.</summary>
public sealed class UiAutomationTests : IDisposable
{
    private readonly ITestOutputHelper _out;
    private readonly ListSink _sink = new();
    private readonly MemoryDiagnosticLog _log = new();
    private UiAutomationCollector? _collector;

    public UiAutomationTests(ITestOutputHelper output) => _out = output;

    private void StartCollector()
    {
        var cfg = new WatcherConfig();
        cfg.Collectors.UiAutomation.ValueSettleSeconds = 3;
        cfg.Collectors.UiAutomation.FocusedFieldPollMs = 250;
        _collector = new UiAutomationCollector(ignoreOwnProcess: false); // sample windows live in this test process
        _collector.Start(new CollectorContext(_sink, new ConfigProvider(cfg), _log, SystemClock.Instance));
        Thread.Sleep(500);
    }

    private void StopCollector()
    {
        _collector?.Stop("test");
        _collector = null;
    }

    private string Stats() => _collector is null ? "(stopped)" : string.Join(", ", _collector.GetStats().Select(kv => kv.Key + "=" + kv.Value));

    public void Dispose()
    {
        _out.WriteLine("stats at the end: " + Stats());
        StopCollector();
        _out.WriteLine("Captured events:" + Environment.NewLine + _sink.Dump());
        foreach (var l in _log.Lines) _out.WriteLine("log: " + l);
    }

    private static TestWindow Form() => new("MPP UI Test Form", f =>
    {
        f.Width = 520;
        f.Height = 420;
        var y = 15;
        TextBox Box(string name, string accessible, bool password = false)
        {
            f.Controls.Add(new Label { Text = accessible, Left = 15, Top = y, AutoSize = true });
            var t = new TextBox { Name = name, AccessibleName = accessible, Left = 150, Top = y, Width = 300, UseSystemPasswordChar = password };
            f.Controls.Add(t);
            y += 40;
            return t;
        }
        Box("searchBox", "Search");
        Box("skuBox", "SKU");
        Box("passwordBox", "Password", password: true);
        Box("cardBox", "Card number");
        f.Controls.Add(new CheckBox { Name = "giftWrap", Text = "Gift wrap", Left = 150, Top = y, AutoSize = true });
        y += 40;
        f.Controls.Add(new Button { Name = "saveButton", Text = "Save", Left = 150, Top = y, Width = 120, Height = 32 });
    });

    private List<WatchEvent> Fields => _sink.OfType(EventTypes.UiFieldValue);
    private List<WatchEvent> Actions => _sink.OfType(EventTypes.UiAction);
    private static string? M(WatchEvent e, string k) => e.Metadata[k]?.ToString();

    [Fact]
    public void Field_values_buttons_and_checkboxes_are_captured_and_secrets_are_not()
    {
        using var w = Form();
        StartCollector();
        Assert.True(Desktop.BringToFront(w.Handle));

        Desktop.Click(w.CenterOf("searchBox"));
        Desktop.TypeText("personalized stationery");
        Desktop.Click(w.CenterOf("skuBox"));           // leaving the field commits its value
        Desktop.TypeText("MA023");
        Desktop.Click(w.CenterOf("passwordBox"));
        Desktop.TypeText("hunter2");
        Desktop.Click(w.CenterOf("cardBox"));
        Desktop.TypeText("4111 1111 1111 1111");
        Desktop.Click(w.CenterOf("giftWrap"));
        Desktop.Click(w.CenterOf("saveButton"));

        Assert.True(Desktop.WaitUntil(() => Actions.Any(a => M(a, "control_name") == "Save"), TimeSpan.FromSeconds(10)), "Save click not captured");
        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "MA023"), TimeSpan.FromSeconds(10)), "SKU value not captured");
        StopCollector();

        var search = Fields.Single(f => M(f, "value") == "personalized stationery");
        Assert.Equal("Search", M(search, "label"));
        Assert.Equal("Edit", M(search, "control_type"));
        Assert.Equal("focus_left", M(search, "trigger"));
        Assert.Equal("MPP UI Test Form", search.WindowTitle);
        Assert.Equal("searchBox", M(search, "automation_id"));

        var save = Actions.Single(a => M(a, "control_name") == "Save");
        Assert.Equal("button_clicked", M(save, "action"));
        Assert.Equal("true", M(save, "is_key_action"));

        var gift = Actions.Single(a => M(a, "control_name") == "Gift wrap");
        Assert.Equal("checkbox_toggled", M(gift, "action"));
        Assert.Equal("On", M(gift, "state_after"));

        var everything = string.Join("\n", _sink.All.Select(EventJson.Serialize));
        Assert.DoesNotContain("hunter2", everything);
        Assert.DoesNotContain("4111", everything);
        Assert.DoesNotContain(Fields, f => M(f, "label") is "Password" or "Card number");
        Assert.DoesNotContain("\"x\":", everything);   // no coordinates anywhere
    }

    [Fact]
    public void Value_is_captured_when_typing_stops_even_if_focus_stays()
    {
        using var w = Form();
        StartCollector();
        Assert.True(Desktop.BringToFront(w.Handle));
        Desktop.Click(w.CenterOf("searchBox"));
        Desktop.TypeText("notebooks");
        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "notebooks"), TimeSpan.FromSeconds(8)), "settled value not captured");
        Assert.Equal("value_settled", M(Fields.Single(), "trigger"));
        StopCollector();
    }

    /// <summary>A box that behaves like a chat app: Enter "sends" and the box is empty right after.</summary>
    private static TestWindow ChatForm() => new("MPP Chat Test Form", f =>
    {
        f.Width = 520;
        f.Height = 260;
        f.Controls.Add(new Label { Text = "Type a message", Left = 15, Top = 15, AutoSize = true });
        var chat = new TextBox { Name = "chatBox", AccessibleName = "Type a message", Left = 150, Top = 15, Width = 300 };
        chat.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            chat.Clear();
            e.SuppressKeyPress = true;
        };
        f.Controls.Add(chat);
        f.Controls.Add(new Label { Text = "Search", Left = 15, Top = 55, AutoSize = true });
        f.Controls.Add(new TextBox { Name = "otherBox", AccessibleName = "Search", Left = 150, Top = 55, Width = 300 });
    });

    [Fact]
    public void A_chat_message_is_captured_when_enter_empties_the_box()
    {
        using var w = ChatForm();
        StartCollector();
        Assert.True(Desktop.BringToFront(w.Handle));
        Desktop.Click(w.CenterOf("chatBox"));
        Desktop.TypeText("running late, be there at 9");
        Thread.Sleep(700);      // the collector re-reads the box a few times a second
        Desktop.PressEnter();   // "send": the text is gone from the box, long before it could settle

        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "running late, be there at 9"), TimeSpan.FromSeconds(8)), "sent chat message not captured");
        var sent = Fields.First(f => M(f, "value") == "running late, be there at 9");
        Assert.Equal("cleared", M(sent, "trigger"));
        Assert.Equal("Type a message", M(sent, "label"));
        StopCollector();
    }

    /// <summary>
    /// A window like an old dialog or an Adobe script window ("MPP Print"): its boxes have no name of their
    /// own, and each sits alone inside a wrapper. Control names are kept short on purpose — a script window
    /// gives its boxes ids like "1", which say nothing.
    /// </summary>
    private static TestWindow NamelessForm() => new("MPP Print", f =>
    {
        f.Width = 460;
        f.Height = 260;
        Panel Wrapped(string name, int top)
        {
            var p = new Panel { Left = 150, Top = top, Width = 240, Height = 30 };
            p.Controls.Add(new TextBox { Name = name, AccessibleName = "", Left = 0, Top = 0, Width = 220 }); // "" = no accessible name at all
            return p;
        }
        f.Controls.Add(new Label { Text = "Copies:", Left = 15, Top = 20, AutoSize = true });
        f.Controls.Add(Wrapped("c1", 15));
        f.Controls.Add(Wrapped("c2", 60));     // no caption before this one
        f.Controls.Add(new Button { Name = "okButton", Text = "OK", Left = 150, Top = 120, Width = 100, Height = 32 });
    });

    [Fact]
    public void A_box_with_no_name_is_logged_under_its_caption_or_its_place_in_the_window()
    {
        using var w = NamelessForm();
        StartCollector();
        Assert.True(Desktop.BringToFront(w.Handle));
        Desktop.Click(w.CenterOf("c2"));
        Desktop.Click(w.CenterOf("c1"));
        Desktop.TypeText("20");
        Desktop.Click(w.CenterOf("c2"));            // leaving the first box commits its value
        Desktop.TypeText("3");
        Desktop.Click(w.CenterOf("okButton"));      // and this commits the second
        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "20") && Fields.Any(f => M(f, "value") == "3"), TimeSpan.FromSeconds(10)), "values not captured");
        StopCollector();

        var copies = Fields.First(f => M(f, "value") == "20");
        var second = Fields.First(f => M(f, "value") == "3");
        _out.WriteLine($"copies: label='{M(copies, "label")}' source='{M(copies, "label_source")}' name='{M(copies, "name")}'");
        _out.WriteLine($"second: label='{M(second, "label")}' source='{M(second, "label_source")}' name='{M(second, "name")}'");

        // Both boxes have no name of their own, and both are still logged under a label that says where it
        // came from. (Which one it is for a window inside this test process depends on what Windows lets the
        // collector see of its own process; the exact captions are checked on the element itself below.)
        foreach (var f in new[] { copies, second })
        {
            Assert.False(string.IsNullOrWhiteSpace(M(f, "label")), "a box with no name was logged without a label");
            Assert.Contains(M(f, "label_source"), new[] { "text_before_field", "position_in_window" });
            Assert.Null(M(f, "name"));
        }
    }

    [Fact]
    public void The_caption_before_a_nameless_box_and_its_place_are_read_from_the_window()
    {
        using var w = NamelessForm();
        Assert.True(Desktop.BringToFront(w.Handle));
        var uia = new UiaClient();
        UiElementInfo ReadBox(string name)
        {
            var p = w.CenterOf(name);
            var el = uia.ElementFromPoint(p.X, p.Y);
            Assert.NotNull(el);
            var info = uia.Read(el!, readValue: false, detailed: false, w.Handle);
            _out.WriteLine($"{name}: type={info.ControlType} name='{info.Name}' id='{info.AutomationId}' class='{info.ClassName}' nearby='{info.NearbyText}' index={info.FieldIndex} path=[{string.Join(" > ", info.AncestorPath)}]");
            return info;
        }

        // The first box sits right after the text "Copies:" — that caption is how it is logged.
        var first = ReadBox("c1");
        Assert.Equal("Edit", first.ControlType);
        Assert.True(string.IsNullOrEmpty(first.Name));
        Assert.Equal("Copies:", first.NearbyText);
        Assert.Equal(1, first.FieldIndex);
        Assert.Equal(("Copies", "text_before_field"), UiEventFactory.FieldLabel(first));

        // The second has nothing before it but the first box: the window and its place tell it apart.
        var second = ReadBox("c2");
        Assert.Null(second.NearbyText);
        Assert.Equal(2, second.FieldIndex);
        Assert.Equal(("MPP Print: box 2", "position_in_window"), UiEventFactory.FieldLabel(second with { WindowTitle = "MPP Print" }));

        // A box that has a name is not looked around at all.
        using var named = Form();
        Assert.True(Desktop.BringToFront(named.Handle));
        var c = named.CenterOf("skuBox");
        var sku = uia.Read(uia.ElementFromPoint(c.X, c.Y)!, readValue: false, detailed: false, named.Handle);
        Assert.Equal("SKU", sku.Name);
        Assert.Null(sku.NearbyText);
        Assert.Equal(0, sku.FieldIndex);
    }

    [Fact]
    public void A_field_that_cannot_be_read_any_more_does_not_stop_later_fields()
    {
        using var w = Form();
        StartCollector();
        Assert.True(Desktop.BringToFront(w.Handle));
        Desktop.Click(w.CenterOf("searchBox"));
        Desktop.TypeText("notebooks");
        Thread.Sleep(600);

        // What a text box inside a dialog that has just closed does: reading it answers "Access is denied".
        // That used to leave the dead box tracked for ever, and no field value was logged again until a restart.
        _collector!.FailNextFieldReadsForTests(3);
        Thread.Sleep(2500);

        Desktop.Click(w.CenterOf("skuBox"));
        Desktop.TypeText("MA023");
        Desktop.Click(w.CenterOf("searchBox")); // leaving the SKU box commits its value
        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "MA023"), TimeSpan.FromSeconds(10)), "field values stopped after a failed read");
        Assert.Contains(Fields, f => M(f, "value") == "notebooks"); // what was typed before the failure is kept

        var stats = _collector.GetStats();
        Assert.True(Convert.ToInt64(stats["errors"]) >= 1, "the failed reads were not counted");
        Assert.Contains("Access is denied", stats["last_error"].ToString());
        StopCollector();
    }

    [Fact]
    public void A_frozen_worker_is_replaced_and_logging_continues()
    {
        using var w = Form();
        var cfg = new WatcherConfig { DebugMode = true };
        cfg.Collectors.UiAutomation.ValueSettleSeconds = 3;
        cfg.Collectors.UiAutomation.FocusedFieldPollMs = 250;
        var collector = new UiAutomationCollector(ignoreOwnProcess: false)
        {
            StallAfter = TimeSpan.FromSeconds(3),
            MonitorEvery = TimeSpan.FromMilliseconds(500),
        };
        _collector = collector;
        var restarted = new ManualResetEventSlim();
        CollectorContext? ctx = null;
        ctx = new CollectorContext(_sink, new ConfigProvider(cfg), _log, SystemClock.Instance)
        {
            // What the collector host does with a reported failure: stop the collector, then start it again.
            ReportFailure = (c, _) =>
            {
                c.Stop("collector_failed");
                c.Start(ctx!);
                restarted.Set();
            },
        };
        collector.Start(ctx);
        Thread.Sleep(500);

        _out.WriteLine("stats before the freeze: " + Stats());
        collector.FreezeWorkerForTests(); // like a call into another program that never returns
        Assert.True(restarted.Wait(TimeSpan.FromSeconds(20)), "the frozen worker was not noticed");
        Thread.Sleep(3000); // a brand-new UI Automation client needs a moment before it sees the focused field
        _out.WriteLine("stats after the restart: " + Stats());

        Assert.True(Desktop.BringToFront(w.Handle));
        Desktop.Click(w.CenterOf("skuBox")); // a first click also ends the menu mode that bringing a window to the front can leave behind
        Desktop.Click(w.CenterOf("searchBox"));
        Desktop.TypeText("notebooks");
        Desktop.Click(w.CenterOf("skuBox"));
        Desktop.Click(w.CenterOf("saveButton"));
        _out.WriteLine("stats after typing: " + Stats());
        Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "notebooks"), TimeSpan.FromSeconds(10)), "field values not logged after the restart");
        Assert.True(Desktop.WaitUntil(() => Actions.Any(a => M(a, "control_name") == "Save"), TimeSpan.FromSeconds(10)), "clicks not logged after the restart");
        Assert.Equal(1L, Convert.ToInt64(collector.GetStats()["worker_restarts"]));
        StopCollector();
    }

    [Fact]
    public void Browser_page_fields_and_buttons_are_captured_in_Edge()
    {
        var edge = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
        }.FirstOrDefault(File.Exists);
        Assert.True(edge is not null, "Microsoft Edge is not installed on this machine");

        var page = new Uri(Path.Combine(AppContext.BaseDirectory, "fixtures", "listing-editor.html")).AbsoluteUri;
        var profile = Path.Combine(Path.GetTempPath(), "mppw-edge-" + Guid.NewGuid().ToString("N"));
        var psi = new ProcessStartInfo(edge!) { UseShellExecute = false };
        foreach (var a in new[] { $"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check", "--disable-sync", "--new-window", "--start-maximized", page })
            psi.ArgumentList.Add(a);
        using var browser = Process.Start(psi)!;
        try
        {
            var uia = new UiaClient();
            IUIAutomationElement? Find(string name)
            {
                IUIAutomationElement? found = null;
                Desktop.WaitUntil(() =>
                {
                    var hwnd = Process.GetProcessesByName("msedge").Select(p => p.MainWindowHandle)
                        .FirstOrDefault(h => h != IntPtr.Zero && MppWatcher.Windows.Interop.NativeMethods.GetWindowTitle(h).Contains("MPP Browser Test"));
                    if (hwnd == IntPtr.Zero) return false;
                    var root = uia.Automation.ElementFromHandle(hwnd);
                    found = root.FindFirst(TreeScope.TreeScope_Descendants, uia.Automation.CreatePropertyCondition(30005 /* Name */, name));
                    return found is not null;
                }, TimeSpan.FromSeconds(30));
                return found;
            }
            Point CenterOf(IUIAutomationElement el)
            {
                var r = el.CurrentBoundingRectangle;
                return new Point((r.left + r.right) / 2, (r.top + r.bottom) / 2);
            }

            var search = Find("Search products");
            Assert.True(search is not null, "Edge did not expose the 'Search products' field through UI Automation");
            StartCollector();

            Desktop.Click(CenterOf(search!));
            Desktop.TypeText("personalized stationery");
            Desktop.Click(CenterOf(Find("SKU")!));
            Desktop.TypeText("PS142");
            Desktop.Click(CenterOf(Find("Password")!));
            Desktop.TypeText("hunter2");
            Desktop.Click(CenterOf(Find("Save listing")!));

            Assert.True(Desktop.WaitUntil(() => Actions.Any(a => M(a, "control_name") == "Save listing"), TimeSpan.FromSeconds(10)), "Save listing click not captured in Edge");
            Assert.True(Desktop.WaitUntil(() => Fields.Any(f => M(f, "value") == "PS142"), TimeSpan.FromSeconds(10)), "SKU value not captured in Edge");
            SaveScreenshot("edge-listing-editor.png");
            StopCollector();

            var q = Fields.Single(f => M(f, "value") == "personalized stationery");
            _out.WriteLine("Edge search field as seen: " + q.Metadata.ToJsonString());
            Assert.Equal("Search products", M(q, "label"));
            Assert.Contains("MPP Browser Test", q.WindowTitle);
            Assert.DoesNotContain("hunter2", string.Join("\n", _sink.All.Select(EventJson.Serialize)));
        }
        finally
        {
            foreach (var p in Process.GetProcessesByName("msedge")) { try { p.Kill(); } catch { } }
            try { Directory.Delete(profile, true); } catch { }
        }
    }

    internal static void SaveScreenshot(string name)
    {
        try
        {
            var folder = Environment.GetEnvironmentVariable("MTLOG_SCREENSHOTS") ?? Path.Combine(AppContext.BaseDirectory, "screenshots");
            Directory.CreateDirectory(folder);
            var b = Screen.PrimaryScreen!.Bounds;
            using var bmp = new Bitmap(b.Width, b.Height);
            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
            bmp.Save(Path.Combine(folder, name), System.Drawing.Imaging.ImageFormat.Png);
        }
        catch { /* screenshots are only a convenience for people reviewing the test run */ }
    }
}
