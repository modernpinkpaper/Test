using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using MppWatcher.Core.Collectors;
using MppWatcher.Core.Diagnostics;
using MppWatcher.Core.Ui;
using MppWatcher.Windows.Interop;

namespace MppWatcher.Windows.Ui;

/// <summary>
/// Phase 2 collector: records finished field values (ui_field_value) and clicks on named
/// controls (ui_action) using Windows UI Automation — no keystrokes, no coordinates, no tree dumps.
///
/// The work is done by a <see cref="UiAutomationSession"/> (one background worker thread). This class
/// only owns the session and watches it: all UI Automation calls go into other programs, and one that
/// never returns would freeze the worker for good while the collector still looked "running" (clicks
/// and field values silently stopped for days). When the worker has made no progress for
/// <see cref="StallAfter"/>, the session is abandoned and the host restarts the collector with a fresh one.
/// </summary>
public sealed class UiAutomationCollector : ICollector
{
    private readonly bool _ignoreOwnProcess;
    private readonly MppWatcher.Core.Activity.ActivityContext? _activity;
    private readonly SopScreenshotter? _sop;
    private readonly object _gate = new();
    private readonly long[] _earlier = new long[UiAutomationSession.CounterCount]; // totals of sessions that have ended
    private UiAutomationSession? _session;
    private CollectorContext? _ctx;
    private System.Threading.Timer? _monitor; // System.Windows.Forms also has a Timer
    private long _workerRestarts;
    private long _suspectTick = -1; // progress mark that already looked stuck at the previous check
    private string? _lastStall;

    public UiAutomationCollector(MppWatcher.Core.Activity.ActivityContext? activity = null, SopScreenshotter? sop = null) : this(ignoreOwnProcess: true, activity, sop) { }

    /// <summary>Tests host their sample windows in the test process, so they turn the self-filter off.</summary>
    internal UiAutomationCollector(bool ignoreOwnProcess, MppWatcher.Core.Activity.ActivityContext? activity = null, SopScreenshotter? sop = null)
    {
        _ignoreOwnProcess = ignoreOwnProcess;
        _activity = activity;
        _sop = sop;
    }

    public string Name => UiEventFactory.CollectorName;
    public string Version => UiEventFactory.CollectorVersion;

    /// <summary>
    /// How long the worker may go without any progress (a step starting, a UI Automation call starting or
    /// returning) before it counts as frozen. Calls give up after 2 s, so a slow or hung application stays
    /// far below this; only a call that never comes back reaches it.
    /// </summary>
    internal TimeSpan StallAfter { get; set; } = TimeSpan.FromSeconds(90);

    /// <summary>How often the worker is checked. It must look frozen at two checks in a row.</summary>
    internal TimeSpan MonitorEvery { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>Test hook: make the current worker hang as if a call into another program never returned.</summary>
    internal void FreezeWorkerForTests() => _session?.FreezeForTests();

    /// <summary>Test hook: make the next re-read of the focused field fail the way a closed dialog does.</summary>
    internal void FailNextFieldReadsForTests(int count) => _session?.FailNextFieldReadsForTests(count);

    public void Start(CollectorContext context)
    {
        var session = new UiAutomationSession(this, _ignoreOwnProcess, _activity, _sop);
        session.Start(context); // throws when UI Automation is not available
        lock (_gate)
        {
            _ctx = context;
            _session = session;
            _suspectTick = -1;
            _monitor?.Dispose();
            _monitor = new System.Threading.Timer(_ => CheckWorker(), null, MonitorEvery, MonitorEvery);
        }
    }

    public void Stop(string reason)
    {
        UiAutomationSession? session;
        lock (_gate)
        {
            _monitor?.Dispose();
            _monitor = null;
            session = _session;
            _session = null;
        }
        if (session is null) return;
        session.Stop(reason);
        lock (_gate) session.AddCountersTo(_earlier);
    }

    public IReadOnlyDictionary<string, object> GetStats()
    {
        var totals = new long[UiAutomationSession.CounterCount];
        UiAutomationSession? session;
        long restarts;
        string? lastStall;
        lock (_gate)
        {
            Array.Copy(_earlier, totals, totals.Length);
            session = _session;
            restarts = _workerRestarts;
            lastStall = _lastStall;
        }
        session?.AddCountersTo(totals);
        var stats = new Dictionary<string, object>
        {
            ["focus_events"] = totals[0], ["clicks_seen"] = totals[1], ["fields_logged"] = totals[2],
            ["actions_logged"] = totals[3], ["sensitive_refused"] = totals[4], ["errors"] = totals[5], ["queue_dropped"] = totals[6],
            ["fields_dropped"] = totals[7], ["worker_restarts"] = restarts,
        };
        if (session?.LastError is { } lastError) stats["last_error"] = lastError;
        if (session?.LastFieldDrop is { } lastDrop) stats["last_field_drop"] = lastDrop;
        if (lastStall is not null) stats["last_stall"] = lastStall;
        return stats;
    }

    /// <summary>Timer callback: has the worker finished a step lately?</summary>
    private void CheckWorker()
    {
        try
        {
            UiAutomationSession? session;
            CollectorContext? ctx;
            lock (_gate)
            {
                session = _session;
                ctx = _ctx;
            }
            if (session is null || ctx is null || session.IsAbandoned) return;

            var (tick, step) = session.Progress;
            var quietMs = Environment.TickCount64 - tick;
            if (quietMs < StallAfter.TotalMilliseconds)
            {
                _suspectTick = -1;
                return;
            }
            // Must look stuck on the same mark twice in a row: right after the PC wakes from sleep the clock
            // has jumped but the worker has simply not run yet.
            if (_suspectTick != tick)
            {
                _suspectTick = tick;
                return;
            }

            lock (_gate)
            {
                if (!ReferenceEquals(_session, session)) return; // stopped or replaced in the meantime
                _workerRestarts++;
                _lastStall = $"{ctx.Clock.Now:yyyy-MM-ddTHH:mm:sszzz} stuck in '{step}' for {quietMs / 1000} s";
                _suspectTick = -1;
            }
            session.Abandon();
            ctx.Log.Warn(Name, $"UI Automation worker is frozen (stuck in '{step}' for {quietMs / 1000} s); starting a fresh one");
            ctx.ReportFailure(this, new TimeoutException(
                $"UI Automation worker stopped answering: stuck in '{step}' for {quietMs / 1000} s (a call into another program never returned). Restarting with a fresh worker."));
        }
        catch (Exception e)
        {
            try { _ctx?.Log.Warn(Name, "Worker check failed", e); } catch { /* a broken log must not break the check */ }
        }
    }
}

/// <summary>
/// One run of the UI Automation worker: its thread, its queue and everything it tracks. A session that
/// froze is abandoned as a whole and never shares state with the session that replaces it.
///
/// - Focus changes come from a UI Automation focus event (event-driven).
/// - While a text field has focus its value is re-read every ~500 ms (faster while it is changing).
/// - A click is only used to ask "which control is at this point?".
/// - Every value goes through <see cref="UiCapturePolicy"/>; password fields are never read.
/// All UI Automation calls happen on one background worker thread.
/// </summary>
internal sealed class UiAutomationSession
{
    internal const int CounterCount = 8;

    private readonly BlockingCollection<Action> _work = new(new ConcurrentQueue<Action>(), 1000);
    private readonly ICollector _owner;
    private readonly int _ownPid;
    private CollectorContext? _ctx;
    private UiCapturePolicy? _policy;
    private FocusedFieldTracker? _tracker;
    private UiaClient? _uia;
    private FocusHandler? _focusHandler;
    private MouseClickListener? _clicks;
    private Thread? _worker;
    private CancellationTokenSource? _cts;
    private IUIAutomationElement? _trackedElement;
    private (string? RuntimeId, DateTimeOffset At) _lastAction;
    private string? _lastFocusRuntimeId;
    private DateTimeOffset _lastFocusCheck;
    private long _focusEvents, _clicksSeen, _fieldsLogged, _actionsLogged, _refusedSensitive, _errors, _dropped, _fieldsDropped;

    private readonly MppWatcher.Core.Activity.ActivityContext? _activity;
    private string? _trackedWindowClass;
    private IntPtr _trackedWindow;
    private string? _trackedLastValue;   // last value seen in the tracked field, to notice changes
    private string? _fieldInputSource;    // "human" | "likely_automated" for the current field
    private (MppWatcher.Core.Ui.UiElementInfo Field, string Value, IntPtr Dialog)? _pendingDialogChoice;
    private readonly SopScreenshotter? _sop;

    // Health: what the worker is doing and when it last started a step (read by the collector's monitor).
    private long _progressTick = Environment.TickCount64;
    private volatile string _step = "starting";
    private volatile bool _abandoned;
    private volatile string? _lastError;
    private volatile string? _lastFieldDrop;
    private int _busyReads;               // polls in a row where the application did not answer in time
    private string? _resumeRuntimeId;     // field let go of with focus still on it, and the text it held
    private string? _resumeValue;
    private string? _goneRuntimeId;       // element that was last dropped as unreadable
    private int _goneRepeats;             // times in a row that same element was dropped
    private int _failFieldReads;          // test hook

    /// <summary>After this many unanswered polls in a row the field is let go (about 30 s at the 2 s UIA timeout).</summary>
    private const int MaxBusyReads = 15;

    public UiAutomationSession(ICollector owner, bool ignoreOwnProcess, MppWatcher.Core.Activity.ActivityContext? activity, SopScreenshotter? sop)
    {
        _owner = owner;
        _ownPid = ignoreOwnProcess ? Environment.ProcessId : -1;
        _activity = activity;
        _sop = sop;
    }

    private string Name => _owner.Name;

    /// <summary>
    /// When the worker last made progress (Environment.TickCount64) and which step it is in. Progress is a
    /// step starting or a UI Automation call starting or returning: an application that is hung makes every
    /// call time out after 2 s, which is slow but not frozen. Frozen is one call that never comes back.
    /// </summary>
    public (long Tick, string Step) Progress
    {
        get
        {
            var tick = Volatile.Read(ref _progressTick);
            var uia = _uia;
            if (uia is not null) tick = Math.Max(tick, uia.LastCallTick);
            return (tick, _step);
        }
    }

    public bool IsAbandoned => _abandoned;

    /// <summary>Type and message of the most recent failed step, for the heartbeat.</summary>
    public string? LastError => _lastError;

    /// <summary>Why a field was last let go of because it could not be read (never a field value), for the heartbeat.</summary>
    public string? LastFieldDrop => _lastFieldDrop;

    /// <summary>The worker is frozen inside a call: nothing it still does may reach the log.</summary>
    public void Abandon() => _abandoned = true;

    public void AddCountersTo(long[] totals)
    {
        totals[0] += Interlocked.Read(ref _focusEvents);
        totals[1] += Interlocked.Read(ref _clicksSeen);
        totals[2] += Interlocked.Read(ref _fieldsLogged);
        totals[3] += Interlocked.Read(ref _actionsLogged);
        totals[4] += Interlocked.Read(ref _refusedSensitive);
        totals[5] += Interlocked.Read(ref _errors);
        totals[6] += Interlocked.Read(ref _dropped);
        totals[7] += Interlocked.Read(ref _fieldsDropped);
    }

    public void Start(CollectorContext context)
    {
        _ctx = context;
        _policy = new UiCapturePolicy(() => context.Config.Current);
        _tracker = new FocusedFieldTracker(() => TimeSpan.FromSeconds(context.Config.Current.Collectors.UiAutomation.ValueSettleSeconds));
        _cts = new CancellationTokenSource();

        var started = new ManualResetEventSlim();
        Exception? startError = null;
        _worker = new Thread(() =>
        {
            try
            {
                _uia = new UiaClient();
                _focusHandler = new FocusHandler(el =>
                {
                    var at = DateTimeOffset.UtcNow; // when Windows told us, not when we get round to it
                    Enqueue(() => OnFocus(el, announced: true, at));
                });
                _uia.Automation.AddFocusChangedEventHandler(null!, _focusHandler);
            }
            catch (Exception e)
            {
                startError = e;
            }
            started.Set();
            if (startError is null) WorkLoop(_cts.Token);
        })
        { Name = "MPP UI Automation worker", IsBackground = true };
        _worker.SetApartmentState(ApartmentState.MTA);
        _worker.Start();
        started.Wait(TimeSpan.FromSeconds(15));
        if (startError is not null) throw new InvalidOperationException("UI Automation is not available", startError);

        if (context.Config.Current.Collectors.UiAutomation.CaptureActions)
        {
            _clicks = new MouseClickListener((x, y) => Enqueue(() => OnClick(x, y)));
            if (!_clicks.Start()) context.Log.Warn(Name, "Mouse click listener unavailable; ui_action events will not be recorded");
        }
    }

    public void Stop(string reason)
    {
        _clicks?.Dispose();
        _clicks = null;
        if (_abandoned)
        {
            // The worker is stuck inside a call and cannot run a goodbye item. Leave it behind (it is a
            // background thread and touches nothing shared any more).
            _cts?.Cancel();
            return;
        }
        var done = new ManualResetEventSlim();
        Enqueue(() =>
        {
            try
            {
                RefreshTrackedValue(_ctx!.Clock.Now);
                Commit(_tracker?.Flush());
                EmitFileDialogChoiceIfClosed(dialogStillOpen: _ => false);
                if (_focusHandler is not null) _uia?.Automation.RemoveFocusChangedEventHandler(_focusHandler);
            }
            catch (Exception e) { _ctx?.Log.Warn(Name, "Error while removing UI Automation handler", e); }
            finally { done.Set(); }
        });
        done.Wait(TimeSpan.FromSeconds(5));
        _cts?.Cancel();
        _worker?.Join(TimeSpan.FromSeconds(5));
    }

    private void Enqueue(Action a)
    {
        if (_abandoned) return;
        if (!_work.TryAdd(a)) Interlocked.Increment(ref _dropped); // never block Windows' callback threads
    }

    private void WorkLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && !_abandoned)
        {
            _step = "waiting";
            Volatile.Write(ref _progressTick, Environment.TickCount64);
            try
            {
                if (_work.TryTake(out var item, PollMs(), ct)) RunStep("queued work", item);
            }
            catch (OperationCanceledException) { break; }
            if (ct.IsCancellationRequested || _abandoned) break;

            // Each step on its own: one that fails must not keep the others from running.
            RunStep("re-read the focused field", PollTrackedField);
            RunStep("check which element has focus", CheckFocusDirectly);
            RunStep("check the file dialog", () => EmitFileDialogChoiceIfClosed(dialogStillOpen: h => NativeMethods.IsWindow(h)));
        }
        if (_abandoned) return;
        // Drain remaining work (e.g. the Stop item).
        while (_work.TryTake(out var rest)) { try { rest(); } catch { } }
    }

    /// <summary>Re-read faster for a few seconds after the text changed, so the words typed just before Enter are seen.</summary>
    private int PollMs()
    {
        var ui = _ctx!.Config.Current.Collectors.UiAutomation;
        var poll = ui.FocusedFieldPollMs;
        if (ui.TypingPollMs > 0 && ui.TypingPollMs < poll && _trackedElement is not null && _tracker?.Current is not null
            && _ctx.Clock.Now - _tracker.LastChange < TimeSpan.FromSeconds(3))
            poll = ui.TypingPollMs;
        return poll;
    }

    private void RunStep(string step, Action work)
    {
        _step = step;
        Volatile.Write(ref _progressTick, Environment.TickCount64);
        try
        {
            work();
        }
        catch (Exception e)
        {
            NoteError(step, e);
        }
    }

    private void NoteError(string step, Exception e)
    {
        var n = Interlocked.Increment(ref _errors);
        _lastError = $"{step}: {e.GetType().Name}: {e.Message}";
        // The first few in full, then one line every 1000 so an ongoing problem stays visible in the log.
        if (n <= 5) _ctx?.Log.Warn(Name, $"UI Automation work item failed ({step})", e);
        else if (n % 1000 == 0) _ctx?.Log.Warn(Name, $"UI Automation work item failed {n} times so far; latest in '{step}'", e);
    }

    private static readonly TimeSpan MaxFocusLag = TimeSpan.FromMilliseconds(300);

    private void OnFocus(IUIAutomationElement element, bool announced, DateTimeOffset? announcedAtUtc = null)
    {
        var step = announced ? "focus change" : "focus found by direct check";
        _step = step;
        try
        {
            HandleFocus(element, announced, announcedAtUtc);
        }
        catch (Exception e)
        {
            // A focus change that failed half-way must never leave the previous field tracked for ever.
            NoteError(step, e);
            DropTrackedField(recheckFocus: false);
        }
    }

    private void HandleFocus(IUIAutomationElement element, bool announced, DateTimeOffset? announcedAtUtc)
    {
        _focusEvents++;
        var uia = _uia!;
        var pid = uia.ProcessIdOf(element);
        if (pid == _ownPid) return;
        var now = _ctx!.Clock.Now;

        // Read the new field's starting value first, as close to the focus moment as possible —
        // but only after a quick check that it is not a password or sensitive-looking field.
        string? startValue = null;
        var quick = uia.QuickIdentity(element);
        if (UiCapturePolicy.FieldControlTypes.Contains(quick.ControlType) && !quick.IsPassword
            && _policy!.EvaluateField(quick with { Value = "x", HasValuePattern = true, ProcessName = null, WindowTitle = null }) is { IsSensitive: false })
        {
            uia.TryReadValue(element, out startValue);
        }
        // If we got to this focus late, the person may already have typed: the starting value is then unknown.
        var lag = announcedAtUtc is { } at ? DateTimeOffset.UtcNow - at : TimeSpan.Zero;
        var initialKnown = announced && lag < MaxFocusLag;

        RefreshTrackedValue(now); // the previous field: the person may have typed its last letters a moment ago

        var info = uia.Read(element, readValue: false, detailed: false, NativeMethods.GetForegroundWindow());
        _lastFocusRuntimeId = info.RuntimeId;
        UiElementInfo? trackable = null;
        if (UiCapturePolicy.FieldControlTypes.Contains(info.ControlType))
        {
            var pre = _policy!.EvaluateField(info with { Value = "x", HasValuePattern = true });
            if (pre.Log)
            {
                if (startValue is null) uia.TryReadValue(element, out startValue);
                trackable = info with { Value = startValue };
            }
            else if (pre.IsSensitive) _refusedSensitive++;
        }
        // A field we let go of a moment ago (the application was busy) and found again unchanged:
        // what it holds was already recorded, so it is the known starting value, not new text.
        if (trackable is not null && !initialKnown && info.RuntimeId is not null && info.RuntimeId == _resumeRuntimeId && trackable.Value == _resumeValue)
            initialKnown = true;
        _resumeRuntimeId = null;
        _resumeValue = null;
        Commit(_tracker!.OnFocus(trackable, now, initialValueKnown: initialKnown));
        _trackedElement = trackable is null ? null : element;
        _trackedWindow = trackable is null ? IntPtr.Zero : NativeMethods.GetForegroundWindow();
        _trackedWindowClass = trackable is null ? null : NativeMethods.GetWindowClass(_trackedWindow);
        _trackedLastValue = trackable?.Value;   // start fresh for the new field
        _fieldInputSource = null;
        _busyReads = 0;
        if (_ctx.Config.Current.DebugMode)
        {
            var name = info.Name is { Length: > 60 } longName ? longName[..60] + "…" : info.Name;
            var startLength = trackable?.Value is { } start ? start.Length.ToString() : "-";
            Debug($"focus: {info.ControlType} '{name}' tracked={trackable is not null} announced={announced} lag={lag.TotalMilliseconds:0}ms startKnown={initialKnown} startLength={startLength}");
        }
    }

    /// <summary>Detail for the diagnostics log, only with debug_mode on. Never a field value.</summary>
    private void Debug(string message)
    {
        var ctx = _ctx;
        if (ctx is not null && ctx.Config.Current.DebugMode) ctx.Log.Debug(Name, message);
    }

    /// <summary>
    /// Notice a change in the tracked field and judge who caused it. If the value changes while there
    /// was keyboard/mouse input a moment ago it is "human"; if it changes with no input just before
    /// (a script or AI set it via UI Automation), it is "likely_automated". Once any human change is
    /// seen the field stays "human" (a person may tidy up an auto-filled value).
    /// </summary>
    private void NoteValueChange(string? value)
    {
        if (value == _trackedLastValue) return;
        _trackedLastValue = value;
        if (NativeMethods.TimeSinceLastInput() <= TimeSpan.FromSeconds(1.5)) _fieldInputSource = "human";
        else if (_fieldInputSource != "human") _fieldInputSource = "likely_automated";
    }

    /// <summary>
    /// Windows does not always announce focus (e.g. a window opens with the cursor already in
    /// its first field). Twice a second, ask which element has focus and treat a change as a
    /// focus event. Two cheap calls.
    /// </summary>
    private void CheckFocusDirectly()
    {
        var now = _ctx!.Clock.Now;
        if (now - _lastFocusCheck < TimeSpan.FromMilliseconds(500)) return;
        _lastFocusCheck = now;
        var focused = _uia!.FocusedElement();
        if (focused is null) return;
        var id = _uia.RuntimeIdOf(focused);
        if (id is null || id == _lastFocusRuntimeId) return;
        _lastFocusRuntimeId = id; // remember even if OnFocus decides to skip it (e.g. our own window)
        OnFocus(focused, announced: false);
    }

    private void PollTrackedField()
    {
        try
        {
            ReadTrackedField();
        }
        catch (Exception e)
        {
            // Whatever went wrong, let go of this field: the next poll must not hit the same wall again.
            NoteError("re-read the focused field", e);
            DropTrackedField(recheckFocus: true);
        }
    }

    private void ReadTrackedField()
    {
        var tracked = _trackedElement;
        if (tracked is null || _tracker?.Current is null) return;
        var now = _ctx!.Clock.Now;
        var read = ReadTracked(tracked, out var value);
        if (read == FieldRead.Busy)
        {
            // The application did not answer in time. Keep the field and ask again, but not for ever.
            Debug($"field read: busy ({_busyReads + 1} in a row) — {_uia!.LastReadFailure}");
            if (++_busyReads < MaxBusyReads) return;
            read = FieldRead.Gone;
        }
        if (read == FieldRead.Gone)
        {
            // The page changed under the field (e.g. search submitted) or its dialog closed: commit the last value seen.
            _fieldsDropped++;
            _lastFieldDrop = $"{now:yyyy-MM-ddTHH:mm:sszzz} {_uia!.LastReadFailure}";
            Debug($"field read: gone — {_uia.LastReadFailure}");
            DropTrackedField(recheckFocus: true);
            return;
        }
        _busyReads = 0;
        _goneRepeats = 0;
        NoteValueChange(value);
        Commit(_tracker.OnValue(value, now)); // typed text that was just emptied (a chat message sent) is logged here
        Commit(_tracker.OnTick(now));
    }

    private FieldRead ReadTracked(IUIAutomationElement element, out string? value)
    {
        if (_failFieldReads > 0)
        {
            _failFieldReads--;
            throw new UnauthorizedAccessException("Access is denied. (test)");
        }
        return _uia!.TryReadValue(element, out value);
    }

    private void RefreshTrackedValue(DateTimeOffset now)
    {
        if (_trackedElement is null || _tracker?.Current is null) return;
        if (_uia!.TryReadValue(_trackedElement, out var value) != FieldRead.Value) return;
        NoteValueChange(value);
        Commit(_tracker.OnValue(value, now));
    }

    /// <summary>
    /// Let go of the field being watched, keeping what was typed in it so far. A field that cannot be read
    /// any more must never block the fields that come after it.
    /// </summary>
    /// <param name="recheckFocus">
    /// True when the field may simply have been busy and still has focus: the direct focus check then
    /// picks it up again and typing keeps being recorded. Tried a few times per element only.
    /// </param>
    private void DropTrackedField(bool recheckFocus)
    {
        var lastValue = _trackedLastValue;
        _trackedElement = null;
        _busyReads = 0;
        try
        {
            Commit(_tracker?.Flush());
        }
        catch (Exception e)
        {
            NoteError("let go of a field", e);
        }
        if (!recheckFocus) return;
        var id = _lastFocusRuntimeId;
        if (id is null) return;
        if (id == _goneRuntimeId) _goneRepeats++;
        else
        {
            _goneRuntimeId = id;
            _goneRepeats = 1;
        }
        if (_goneRepeats > 3) return;
        _resumeRuntimeId = id;
        _resumeValue = lastValue;
        _lastFocusRuntimeId = null;
    }

    private void Commit(FieldCommit? commit)
    {
        if (commit is null || _abandoned) return;
        var decision = _policy!.EvaluateField(commit.Element);
        if (!decision.Log)
        {
            if (decision.IsSensitive) _refusedSensitive++;
            return;
        }
        _ctx!.Sink.Emit(UiEventFactory.FieldValue(commit.Element, decision, commit.Trigger, commit.Edited, _ctx.Clock.Now, commit.PreviousValue, _fieldInputSource));
        _fieldsLogged++;
        if (decision.IncludeValue) RememberFileDialogChoice(commit.Element, decision.Value!);
    }

    /// <summary>
    /// The standard Windows Open/Save dialog: its file-name box has control id 1148 in every language.
    /// In a browser this means files were picked for an upload on the page that opened the dialog.
    /// We record what was picked and where — not whether the website accepted the upload.
    /// The box can be read while the name is still being typed (its suggestion list takes focus for
    /// a moment), so only the last value is kept and it is logged once, when the dialog closes.
    /// </summary>
    private void RememberFileDialogChoice(MppWatcher.Core.Ui.UiElementInfo field, string value)
    {
        if (_trackedWindowClass != "#32770") return;
        if (field.AutomationId != "1148" && !(field.Name ?? "").StartsWith("File name", StringComparison.OrdinalIgnoreCase)) return;
        _pendingDialogChoice = (field, value, _trackedWindow);
    }

    private void EmitFileDialogChoiceIfClosed(Func<IntPtr, bool> dialogStillOpen)
    {
        if (_pendingDialogChoice is not { } pending || dialogStillOpen(pending.Dialog)) return;
        _pendingDialogChoice = null;
        EmitFileDialogSelection(pending.Field, pending.Value);
    }

    private void EmitFileDialogSelection(MppWatcher.Core.Ui.UiElementInfo field, string value)
    {
        if (_abandoned) return;
        var files = ParseFileNames(value);
        if (files.Count == 0) return;
        var ctx = _ctx!;
        var browsers = ctx.Config.Current.Collectors.Browser.Browsers;
        var isBrowser = browsers.Any(b => string.Equals(b, field.ProcessName, StringComparison.OrdinalIgnoreCase));
        var e = _owner.NewEvent(isBrowser ? MppWatcher.Core.Events.EventTypes.UploadFileSelected : "file_dialog_selection", ctx.Clock.Now);
        e.Application = field.ApplicationName ?? field.ProcessName;
        e.ProcessName = field.ProcessName;
        e.ProcessId = field.ProcessId;
        e.WindowTitle = field.WindowTitle;
        e.Metadata["files"] = new System.Text.Json.Nodes.JsonArray(files.Select(f => (System.Text.Json.Nodes.JsonNode)System.Text.Json.Nodes.JsonValue.Create(f)!).ToArray());
        e.Metadata["file_count"] = files.Count;
        e.Metadata["dialog_title"] = field.WindowTitle;
        var skus = files.SelectMany(f => MppWatcher.Core.Files.SkuFinder.Find(f, ctx.Config.Current.Collectors.Files.SkuPatterns)).Distinct().ToList();
        if (skus.Count > 0) e.Metadata["sku_candidates"] = new System.Text.Json.Nodes.JsonArray(skus.Select(s => (System.Text.Json.Nodes.JsonNode)System.Text.Json.Nodes.JsonValue.Create(s)!).ToArray());
        // Chromium shows file dialogs from a helper process, so fall back to the page last seen in the browser.
        if (isBrowser && (_activity?.LatestPageOfProcess(field.ProcessId) ?? _activity?.LatestPage(ctx.Clock.Now, TimeSpan.FromMinutes(30))) is { } page)
        {
            e.Url = page.Url;
            e.Domain = page.Domain;
            e.PageTitle = page.PageTitle;
            var info = MppWatcher.Core.Activity.ActivityContext.PageJson(page.Info, compact: true);
            if (info.Count > 0) e.Metadata["page"] = info;
            e.Metadata["upload_confirmed"] = false; // only the choice of files is seen, not the website's result
        }
        ctx.Sink.Emit(e);
    }

    /// <summary>File name box text: one name, a full path, or several quoted names ("a.png" "b.png").</summary>
    internal static List<string> ParseFileNames(string value)
    {
        var v = value.Trim();
        if (!v.Contains('"')) return v.Length == 0 ? new() : new() { v };
        return System.Text.RegularExpressions.Regex.Matches(v, "\"([^\"]+)\"").Select(m => m.Groups[1].Value.Trim()).Where(s => s.Length > 0).ToList();
    }

    private void OnClick(int x, int y)
    {
        _step = "click";
        _clicksSeen++;
        var uia = _uia!;
        var hit = uia.ElementFromPoint(x, y);
        if (hit is null) return;
        var target = uia.FindActionable(hit);
        if (target is null || uia.ProcessIdOf(target) == _ownPid) return;

        var type = uia.ControlTypeOf(target);
        if (type is "CheckBox" or "RadioButton") Thread.Sleep(150); // let the app apply the new state first

        var info = uia.Read(target, readValue: false, detailed: false, NativeMethods.RootWindowFromPoint(x, y));
        var now = _ctx!.Clock.Now;
        if (info.RuntimeId is not null && info.RuntimeId == _lastAction.RuntimeId && now - _lastAction.At < TimeSpan.FromSeconds(1)) return; // double click
        _lastAction = (info.RuntimeId, now);

        var decision = _policy!.EvaluateAction(info);
        if (!decision.Log || _abandoned) return;
        _ctx.Sink.Emit(UiEventFactory.Action(info, decision, "click", now));
        _actionsLogged++;
        MaybeSopShot(info.Name ?? info.ControlType, "click", x, y);
    }

    /// <summary>During an SOP recording, save a screenshot of this step and emit a sop_screenshot event.</summary>
    private void MaybeSopShot(string? about, string trigger, int clickX = -1, int clickY = -1)
    {
        if (_sop is null) return;
        var file = _sop.MaybeCapture(about, clickX, clickY);
        if (file is null) return;
        var e = _owner.NewEvent(MppWatcher.Core.Events.EventTypes.SopScreenshot, _ctx!.Clock.Now);
        e.Metadata["screenshot_file"] = file;
        e.Metadata["trigger"] = trigger;
        if (!string.IsNullOrEmpty(about)) e.Metadata["after_step"] = about;
        _ctx.Sink.Emit(e);
    }

    /// <summary>Test hook: block the worker inside a queued item, like a call into another program that never returns.</summary>
    internal void FreezeForTests() => Enqueue(() => new ManualResetEventSlim(false).Wait());

    /// <summary>Test hook: the next <paramref name="count"/> re-reads of the focused field fail with "Access is denied".</summary>
    internal void FailNextFieldReadsForTests(int count) => _failFieldReads = count;

    /// <summary>COM callback object for UI Automation focus events. Must return quickly.</summary>
    [ComVisible(true)]
    private sealed class FocusHandler : IUIAutomationFocusChangedEventHandler
    {
        private readonly Action<IUIAutomationElement> _onFocus;
        public FocusHandler(Action<IUIAutomationElement> onFocus) => _onFocus = onFocus;
        public void HandleFocusChangedEvent(IUIAutomationElement sender) => _onFocus(sender);
    }
}
