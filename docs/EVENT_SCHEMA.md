# Event schema (schema_version 1)

Every event is one JSON object. In the database it is stored as JSON; exports are
JSON Lines (one event per line).

## Common fields (every event)

| Field | Type | Meaning |
|---|---|---|
| `schema_version` | int | Format version. Currently `1`. |
| `event_id` | string | Unique id (32 hex chars). Use it to remove duplicates. |
| `timestamp_utc` | string | When it happened, UTC, fixed format `2026-09-22T13:31:20.500Z`. |
| `timestamp_local` | string | Same moment in the PC's local time with offset, `2026-09-22T09:31:20.500-04:00`. |
| `computer_id` | string | `computer_id` from config, else the Windows computer name. |
| `employee_id` | string | From config (per Windows user map, else default). Falls back to the PC name when not set, so one PC = one person with no list to maintain. |
| `windows_username` | string | `DOMAIN\user`. |
| `event_type` | string | See below. |
| `application` | string? | Friendly app name from the exe ("Google Chrome", "Adobe Photoshop 2025"). |
| `process_name` | string? | Process name without `.exe` ("chrome", "Photoshop"). |
| `process_id` | int? | Windows process id. |
| `window_title` | string? | Window title text. |
| `domain` | string? | Website domain (Phase 3). |
| `url` | string? | Sanitized URL (Phase 3). |
| `page_title` | string? | Web page title (Phase 3). |
| `session_id` | string? | The foreground session this event belongs to. |
| `task_context_id` | string? | Reserved for later analysis. Always empty for now. |
| `watcher_run_id` | string | New value each time the watcher starts. |
| `sequence` | int | Increasing counter within one run. Tie-breaker for equal timestamps. |
| `collector` | string | Which part produced it: `activity`, `process`, `watcher`. |
| `collector_version` | string | Version of that collector. |
| `metadata` | object | Event-specific details (below). |

Timestamps can be **back-dated**: e.g. a session start is the moment the window came
to the front, not the moment the watcher confirmed it; an idle start is the time of
the last input. Always sort by `timestamp_utc`, then `sequence`.

## Foreground sessions

### `app_session_start`
A window came to the front (and stayed ≥ 1 s), or its title changed meaningfully (≥ 2 s).

| metadata | |
|---|---|
| `session_start` | local ISO time |
| `foreground` | `true` |
| `executable_path` | full exe path |
| `window_class` | Win32 class name (e.g. `Chrome_WidgetWin_1`, `XLMAIN`) |
| `window_handle` | hex handle, e.g. `0x40A2E` (tells two windows of the same app apart) |
| `monitor` | e.g. `DISPLAY1 (primary)` |
| `previous_session_id` | the session that ended just before |
| `returning_to_session_id` | set if the same app + title was seen in the last 4 h |
| `seconds_since_last_visit` | with the above |

### `app_session_end`
| metadata | |
|---|---|
| `session_start`, `session_end` | local ISO times |
| `duration_seconds` | total |
| `active_seconds` | duration minus idle |
| `idle_seconds` | idle time inside this session |
| `end_reason` | `foreground_changed`, `title_changed`, `workstation_locked`, `system_suspend`, `session_ending`, `watcher_stopped`, `activity_gap`, `watcher_crash_recovered`, `collector_failed` |
| `next_application`, `next_process_name` | what came next (if known) |
| `next_window_title` | new title when the same app continued (e.g. next page) |
| `title_changes` | only if `split_sessions_on_title_change` is off |
| `recovered_from_run_id`, `end_time_is_approximate` | only for `watcher_crash_recovered` |

### `window_title_changed`
Only when `split_sessions_on_title_change` is `false`. `metadata.previous_title`.

## Idle

- `idle_start` — timestamp = last input. `metadata.idle_start`, `detected_at`, `idle_threshold_seconds`.
- `idle_end` — timestamp = first new input. `metadata.idle_start`, `idle_end`, `idle_seconds`, `end_reason` (`input_resumed`, `workstation_locked`, ...).

Only the **time** of the last keyboard/mouse input is used. No keys, no mouse positions.

## Workstation and power

| Type | metadata |
|---|---|
| `workstation_locked` | – |
| `workstation_unlocked` | `locked_seconds` |
| `system_suspend` | – |
| `system_resume` | `suspended_seconds` |
| `session_ending` | `kind`: `logoff` or `shutdown` |
| `activity_gap` | `gap_start`, `gap_end`, `gap_seconds`, `explanation` |

## UI Automation (Phase 2)

Collector `ui_automation`. Common metadata for both types:

| metadata | |
|---|---|
| `control_type` | `Edit`, `ComboBox`, `Button`, `Hyperlink`, `TabItem`, `CheckBox`, ... |
| `name` | accessible name of the control |
| `automation_id` | developer id of the control, if any (e.g. `searchBox`, `sku`) |
| `class_name`, `framework` | e.g. `Chrome`, `WinForm`, `Win32`, `WPF`, `XAML` |
| `context_path` | up to 4 named ancestors, closest first, e.g. `["Group 'Personalization'", "Document 'Etsy'"]` |

`application`, `process_name`, `window_title` describe the window the control is in.

### `ui_field_value`
The **finished** value of a text field or drop-down. Never keystrokes.

| metadata | |
|---|---|
| `label` | the field's label (labeled-by), else its name — e.g. `Search`, `SKU`. A box that has neither (old Win32 dialogs, Adobe script windows such as the `MPP Print` pop-up, some web forms) is still given a label since 0.2.1 — see `label_source` |
| `label_source` | absent when `label` is the field's own label or name. Otherwise where the label came from: `text_before_field` (the caption shown right before the box, e.g. `Copies`), `automation_id` (the id the page or program gave the box, when it reads like a name, e.g. `myo-table-sort-order`) or `position_in_window` (the window and the box's place among the boxes around it, e.g. `MPP Print: box 1`). `name` stays empty for such a box |
| `value` | the value, e.g. `personalized stationery` (URLs are sanitized) |
| `value_omitted`, `value_omitted_reason` | value not stored because it is too long or multi-line for the current settings (`store_long_text`, `max_value_length`, `long_text_max_length`); only `value_length` is kept |
| `value_length` | characters |
| `previous_value` | the value before the edit, when known (before→after — e.g. an ads bid `0.75` → `0.90`); only when `value` itself is stored |
| `input_source` | `human` (keyboard/mouse input as it changed) or `likely_automated` (the value changed with no input just before — a script/AI filled it); omitted when unknown |
| `trigger` | `focus_left` (user left the field), `value_settled` (value unchanged for 4 s while the field kept focus, e.g. search + Enter) or `cleared` (typed text that was in the box just before the box was emptied in one step — e.g. a chat message sent with Enter; the text was typed, whether it was sent or wiped is not known) |
| `edited` | `true` — only changed fields are reported |

Sensitive fields never produce this event (see PRIVACY.md).

### `ui_action`
A click on a named control. Only the control is recorded, never the click position.

| metadata | |
|---|---|
| `action` | `button_clicked`, `link_clicked`, `tab_selected`, `menu_item_clicked`, `item_selected`, `checkbox_toggled`, `option_selected` |
| `control_name` | e.g. `Save`, `Publish`, `Inventory` |
| `is_key_action` | `true` when the name contains a business keyword (Save, Publish, Upload, Import, Export, Search, Download, Print, Submit, Update, ...; configurable) |
| `state_after` | for check boxes / radio buttons: `On`, `Off`, `Selected` |
| `trigger` | `click` |

## Browser pages (Phase 3)

### `browser_page`
A new page became visible in the front browser window (Chrome, Edge, Firefox, Brave, Opera,
Vivaldi). Read from the browser's own address bar through UI Automation — no extension.
Recorded once the address and title have stayed the same for about a second (page loaded).

Common fields: `url` (sanitized), `domain` (without `www.`), `page_title` (the page's own title).

| metadata | |
|---|---|
| `browser` | `msedge`, `chrome`, ... |
| `site` | `amazon`, `seller_central`, `amazon_ads`, `keepa`, `etsy`, `shopify`, `google_sheets`, `google_docs`, `google_slides`, `google_drive`, `gmail`, `chatgpt`, `other` |
| `page_type` | e.g. `product`, `search`, `listing_editor`, `inventory`, `search_query_performance`, `orders`, `order_detail`, `product_editor`, `product_import`, `listings_manager`, `document`; Amazon Ads: `campaigns`, `campaign_detail`, `ad_group`, `targeting`, `search_terms`, `bulk_operations`, `reports` |
| `module` | readable screen name, e.g. `Search Query Performance`, `Manage All Inventory`, `Edit Listing`, `Campaign (SP)` |
| `asins`, `skus`, `listing_ids`, `product_ids`, `order_ids` | identifiers found in the URL (and in headings like "Seller SKU: MA023") |
| `search_term` | e.g. Amazon `k=`, Keepa `#!search/1-term`, Seller Central `searchTerm=`, Shopify `query=` |
| `filters` | report settings from the URL, e.g. `{"reporting-range": "weekly", "weekly-week": "2026-09-13"}`; Amazon Ads: `ad_program` (SP/SB/SD), `campaign_id`, `ad_group_id` |
| `item_title` | product/listing/document title when it can be told from the page title |
| `document_id` | Google Sheets/Docs/Drive id, ChatGPT conversation id |
| `headings` | up to 8 page headings — **only on business sites** (`collectors.browser.page_text_domains`) |
| `url_sanitized` | `true` if tokens/session ids were removed |

### Page context on other events
Every `app_session_start`/`app_session_end`, `ui_field_value` and `ui_action` that happens in a
browser window gets the page's `url`, `domain`, `page_title` and a compact `metadata.page`
object (`site`, `page_type`, `module`, `asins`, `skus`, ...). Events also get the open
`session_id`. Example:

```json
{"event_type":"ui_action","application":"Microsoft Edge","domain":"sellercentral.amazon.com",
 "url":"https://sellercentral.amazon.com/abis/listing/edit?sku=MA023&asin=B0CXYZ1234",
 "metadata":{"action":"button_clicked","control_name":"Save and finish","is_key_action":true,
   "page":{"site":"seller_central","page_type":"listing_editor","module":"Edit Listing","asins":["B0CXYZ1234"],"skus":["MA023"]}}}
```

## Files, documents and printing (Phase 4)

### Document on app sessions
`app_session_start`/`app_session_end` of Photoshop, InDesign, Illustrator, Excel, Word, Acrobat,
Notepad, Notepad++ and VS Code get `metadata.document`, read from the title bar:
`{"name": "MA023-main.psd", "extension": "psd", "unsaved": true, "sku_candidates": ["MA023"]}`.

### File events
Watched folders (default Desktop, Documents, Downloads, Pictures + subfolders). One event per
real action; temp/lock files ignored. **File contents are never read.**

| Type | Meaning |
|---|---|
| `file_created` | a new file appeared |
| `file_saved` | an existing file was saved (many notices / Office "safe save" = one event) |
| `file_renamed` | renamed in the same folder (`old_path`, `old_file_name`) |
| `file_moved` | moved between watched folders (`old_path`) |
| `file_deleted` | deleted |
| `file_downloaded` | a browser finished a download (its temp file was renamed to the real name), in any watched folder. Since 0.2.1 a file that a program or script writes into the Downloads folder is `file_created`, not a download. InDesign lock files (`*.idlk`) are not reported at all. |
| `file_opened` | Windows added the file to Recent Items (most programs do this when opening a file) |
| `file_bulk_activity` | more than `bulk_threshold` actions at once (e.g. unzip): `total`, `counts`, `folders`, `sample_files`, `sku_candidates` |

Metadata: `path`, `file_name`, `folder`, `extension`, `size_bytes`, `sku_candidates`, and either
`foreground_application`/`foreground_process` (app in front at the time — a strong hint, not
proof, of which program did it) or, for downloads, `source_page` (`url`, `domain`, `site`,
`page_type`, ... of the page open just before) with `source_is_inferred: true`.

### Uploads
`upload_file_selected`: files picked in a browser's standard "Open" dialog — `files`,
`file_count`, `sku_candidates`, the page (`url`, `domain`, `metadata.page`) and
`upload_confirmed: false` (the watcher sees the choice, not the website's result).
In other apps the same dialog gives `file_dialog_selection` with `dialog_title`.
Windows also adds files picked in an Open dialog to Recent Items, so the same file usually also
appears as `file_opened` a moment later.

### Printing
| Type | metadata |
|---|---|
| `print_job` | `printer`, `document_name`, `job_id`, `total_pages`, `size_bytes`, `status`, `problem`, `sku_candidates`, `foreground_application` |
| `print_job_finished` | same + `pages_printed`, `seconds_in_queue` |
| `printer_problem` | `printer`, `reason` (e.g. "Out of paper", "Paper jam", "Offline", "cleared"), `resolved` (true when back to normal), `foreground_application` |

## Processes (background activity)

| Type | metadata |
|---|---|
| `process_inventory` | at start: `processes` = list of `{process_name, application, instances, has_window}` |
| `process_started` | `has_window`, `executable_path`, `process_start`, `running_instances`, `foreground: false` |
| `process_exited` | `run_seconds`, `exit_time_is_approximate` (found at the next 15 s scan) |

Noise such as `svchost` is ignored (configurable). Apps with many helper processes
(Chrome, Adobe) are collapsed: one start when the first appears, one exit when the last goes.
**Command lines are not recorded.**

## Watcher health

| Type | metadata |
|---|---|
| `watcher_started` | `watcher_version`, `os_version`, `config_path`, `config_hash`, `config_error`, `collectors_enabled`, `database_path`, `fallback_events_imported`, `mode` |
| `watcher_stopped` | `reason`, `uptime_seconds`, `events_written` |
| `watcher_heartbeat` | every 15 min: `memory_mb`, `cpu_seconds_total`, `events_written`, `events_pending_upload`, `queue_length`, `collectors[]`. The `ui_automation` entry also has `errors`, `last_error` (latest failed step), `worker_restarts` and `last_stall` (the worker froze inside a call into another program and was replaced) — see TROUBLESHOOTING.md. The `local_api` entry has `accepted` and `rejected`, and since 0.2.1, once something was refused: `rejected_reasons` (count per reason, e.g. `"409 duplicate request (replay)": 12`), `rejected_event_types` (count per event type, only for requests that carried a valid signature) and `last_rejection` (time, status and reason of the latest one; never the content of a request) |
| `collector_status` | `collector_name`, `status` (`running`, `failed`, `disabled_after_repeated_failures` — off for an hour, then started again), `error` |
| `config_changed` | `config_hash` |

## Privacy markers

If a block rule matched, the event is kept for timing but details are removed:
`application`/`window_title`/... become `"[excluded]"`, and `metadata.excluded = true`,
`metadata.excluded_reason` = `blocked_application` / `blocked_window_title` /
`blocked_domain` / `domain_not_in_allowed_list` / `blocked_url`.
`metadata.url_sanitized = true` means tokens were removed from the URL.

## Planned (Phase 2–5)

`automation_run` and other events from the local API for scripts (Phase 5).
These will be added to this document when built.

## Example

A full simulated morning is in [examples/simulated-morning.jsonl](examples/simulated-morning.jsonl)
with the viewer text in [examples/simulated-morning.txt](examples/simulated-morning.txt).

```json
{"schema_version":1,"event_id":"3f85fcedc26044bd9669ea3d38fd947c",
 "timestamp_utc":"2026-09-22T13:31:20.500Z","timestamp_local":"2026-09-22T09:31:20.500-04:00",
 "computer_id":"MPP-DESK-03","employee_id":"EMP001","windows_username":"MPP\\jane",
 "event_type":"app_session_end","application":"Adobe Photoshop 2025","process_name":"Photoshop",
 "process_id":10244,"window_title":"MA024-main.psd @ 66.7% (RGB/8)","domain":null,"url":null,
 "page_title":null,"session_id":"7ce77ba6d29e4cdfbca44cf4844ef107","task_context_id":null,
 "watcher_run_id":"3f6c0d2a9b8e4d1f8a7c6b5e4d3c2b1a","sequence":12,
 "collector":"activity","collector_version":"1.0.0",
 "metadata":{"session_start":"2026-09-22T09:19:20.500-04:00","session_end":"2026-09-22T09:31:20.500-04:00",
   "duration_seconds":720,"active_seconds":179.5,"idle_seconds":540.5,
   "end_reason":"foreground_changed","foreground":true,
   "next_process_name":"chrome","next_application":"Google Chrome"}}
```

## Export files

`<export folder>/<employee_id>/<yyyy-MM-dd>/events_HH00_HH00_<computer_id>.jsonl`,
using each event's local time. The default export folder is `G:\My Drive\Personal\mpp activity`
(Google Drive for desktop). Each PC writes its own files, so Drive never has two writers per file. Files are appended to. Delivery is *at least once*:
de-duplicate by `event_id` when reading.
