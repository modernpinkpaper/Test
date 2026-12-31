# Troubleshooting

First look at the diagnostics log: `%LOCALAPPDATA%\MT Log\logs\diagnostics-YYYY-MM-DD.log`
(tray → **Open diagnostic logs**). Set `"debug_mode": true` for more detail.

| Problem | What to check |
|---|---|
| No tray icon | Task Scheduler → "MT Log" → History / Last Run Result. Is `show_tray_icon` false? Is `MTLog.exe` in Task Manager → Details? |
| Watcher not starting at logon | Task exists? Run `Start-ScheduledTask "MT Log"`. Check the task's user group is "Users". |
| Viewer says "Watcher NOT running" | The agent is not running in *this* Windows session. Start it from the Start Menu task or sign out/in. |
| Viewer says "Waiting for database" | The watcher has not written yet, or runs with a different `data_folder`/`--data`. |
| No `app_session_*` events | Windows may be blocking foreground info (remote session without desktop, locked screen). Run `MTLog.exe --smoke-test 20` and read the report. |
| Elevated (admin) apps show only a name | Normal: an un-elevated program can read the title and exe path of elevated windows, but Phase 2 UI Automation will be limited for them. |
| Store apps show as `ApplicationFrameHost` | Should be resolved automatically; if not, report the window title. |
| Sessions too short / too many | Increase `title_stable_ms`, or set `split_sessions_on_title_change` to false. |
| `activity_gap` events | The watcher was not running for > 60 s while the session was open: sleep without notice, heavy freeze, or the process was killed. |
| `end_reason: watcher_crash_recovered` | The previous run did not stop cleanly (crash, forced kill, power loss). Check the log around that time. |
| `collector_status: failed` | Error text is in the event and the log. The collector restarts automatically (max 5 times per hour, then once more an hour later). |
| Typed text (`ui_field_value`) stopped but clicks are still logged | Look at the `ui_automation` entry of the latest `watcher_heartbeat`: `errors` climbing with `fields_logged` standing still means a field could not be read; `last_error` says why. From 0.2.0 an unreadable field is let go of at once (it used to block every later field until a restart). |
| Clicks **and** typed text stopped, other events continue | The UI Automation worker froze inside a call into another program (`queue_dropped` climbing, the other counters standing still). From 0.2.0 this is noticed within about 2 minutes: the collector reports `collector_status: failed` ("stopped answering: stuck in ..."), restarts with a fresh worker, and the heartbeat shows `worker_restarts` and `last_stall`. |
| A script's events are missing (`local_api` `rejected` climbing) | The latest `watcher_heartbeat` says why: `collectors[]` → `local_api` → `rejected_reasons`. `401 bad signature` = the script uses a different secret than this PC's MT Log (reinstall the script / re-read the secret). `401 timestamp too old or in the future` = the PC clock or the script's clock is off. `409 duplicate request (replay)` = the same event was sent twice in the same second (nothing lost). `429 too many events` = more than `max_events_per_minute`. `rejected_event_types` names the event types that were refused. |
| Events not exported | Tray → Status: "Waiting for export". With the default Google Drive folder: is Google Drive for desktop running and signed in (a drive with a `My Drive` folder)? Otherwise check `export.destination_folder` exists and is writable; failed batches keep `retry_count` and retry every 15 min. |
| Config changes ignored | Log shows "Invalid config JSON"? The last good config stays active. Some settings need a restart (see CONFIGURATION.md). |
| `fallback/` folder has files | The database could not be written for a while. They are imported automatically next start. |

## Useful commands

```powershell
# self-test with a report
& "C:\Program Files\MT Log\MTLog.exe" --smoke-test 20 --result C:\Temp\smoke.txt

# restart the watcher for all signed-in users
Stop-ScheduledTask "MT Log"; Get-Process MTLog -ea 0 | Stop-Process -Force; Start-ScheduledTask "MT Log"
```

The database is plain SQLite and can be opened with "DB Browser for SQLite" (read-only
while the watcher runs): `SELECT timestamp_utc, event_type, application, json FROM events ORDER BY id DESC LIMIT 100;`
