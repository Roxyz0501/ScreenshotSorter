# Validation

## 1.0.0.3 — 2027-01-01 JST

- The only registered command is /screenshotsorter. Its handler opens the plugin window and ignores arguments. The command reference uses the registration constant and the seven localized help strings. There are no subcommands or external plugin dependencies.
- Verified matching SHA-256 values for StandardPluginCommands.cs, StandardPluginTabs.cs and StandardPluginInfo.cs against the three canonical templates. In the isolated ImGui host the tabs appear as Settings, Commands, Language settings and Support. Checked all seven language layouts and glyphs. The command row has no subcommand column. Clicking its icon delivered exactly /screenshotsorter to the isolated clipboard callback. Opening the tab did not copy anything.
- Passed 2,555 UI, lifecycle and layout checks and 394 managed/filesystem checks. Viewing caused zero configuration writes, catalog reads or installer opens. The existing MSB3246 warning is limited to the UI fixture. Clean Release build had zero warnings and errors. Verified all five ZIP entries and the bilingual source and package listing. Live game integration and the OS clipboard were not exercised.

## 1.0.0.2 — 2026-12-12 JST

Only screenshot observation, capture validation and file movement changed at runtime. The scheduling detour still forwards the original arguments exactly once and uses the UI and Group Pose state from before scheduling. It reads the storage directory only after acceptance. Protected captures skip all native path conversions. Missing directory information leaves the image in place. The observer skips locking when the volatile pending reference is empty and checks pending again inside the lock for all active work.

The native slot has only one completion. A rejected request leaves the first capture pending. If a second request is accepted before the previous result can be identified, the observer drops the ambiguous association and leaves the images in place. Completion consumes a pending capture at most once. There is no path-based cooldown that could suppress a later independent capture. No screenshot watcher, directory sweep or new background task was added. The original bounded move queue, retries, lifecycle and settings writer are unchanged.

The rename path uses the exclusive source handle without opening a buffered stream. The copy path reads the known length in 128 KiB chunks, clears the borrowed buffer on return and no longer issues an extra end-of-file read. Each move checks destination ancestors afresh. No directory trust is cached across captures. The copy path retains the flush to disk, length check, no-overwrite publication and source-handle deletion only after commitment. Only an owned, uncommitted temporary file needs cleanup.

### Measurements

Windows x64, .NET SDK 10.0.401, Release, tiered compilation disabled, same machine and same path depth. The baseline used 1.0.0.1 (bd02c79) with the same optional measurement fixture. Run `dotnet run --project UiTests/UiTests.csproj -c Release --no-restore -- artifacts/perf-20261212 --measure` with `DOTNET_TieredCompilation=0` after restore. One warm-up round was excluded, followed by seven rounds. Values below are medians of round averages. Managed allocations use the current thread counter and exclude initial pool warm-up.

| Operation | Calls per round | Before | After | Allocated bytes/call before → after |
| --- | ---: | ---: | ---: | ---: |
| Idle framework update with empty observer | 1,000,000 | 27.4 ns | 16.0 ns | 0 → 0 |
| Accept and validate a completed capture with prebuilt paths | 50,000 | 862.7 ns | 623.4 ns | 1,208 → 40 |
| Same-volume handle rename | 8 | 6.97 ms | 5.63 ms | 5,280 → 3,528 |
| Forced copy and delete | 8 | 589.03 ms | 229.37 ms | 267,680 → 3,664 |

The UI fixture calls the real Update method with an idle observer, a synthetic configuration and no native hook. The valid completion measurement excludes game callbacks. Each file was 262,161 synthetic bytes. Setup, content comparison and cleanup are outside timing. Windows process I/O counters per round showed zero read, write and other operations for idle and completion in both runs. For eight renames, read/write counts stayed at 0/0 and other operations went from 584 to 536. For eight forced copies, reads went from 32 to 24, writes stayed at 24 and other operations went from 808 to 736. These are process counters, not physical SSD metrics. Synchronous disk flushes and concurrent machine load vary substantially. File times describe this run only and do not predict a particular disk's throughput or game FPS.

### Verification and limits

- 394 managed/filesystem checks passed, including rejected and accepted overlap, duplicate completion, protected and failed captures, 12 queued screenshots with exact byte comparisons, empty files, mixed-case extensions, buffer boundaries, non-overwrite, source lock, cancellation after copy, post-commit failure and backup recovery. The settings fixture recorded eight commits and 2,144 logical bytes. Unchanged viewing caused zero commits.
- 2,447 native layout, language, glyph, UI and lifecycle checks passed. The UI test fixture retained the pre-existing MSB3246 host-reference warning. Clean plugin Release build had zero warnings and errors. The five packaged files match the staged DLL, manifest, icon, license and README. Assembly and manifest report 1.0.0.2 and the manifest retains API 15 and both public URLs.
- The four files under the shared templates, both local standard sources, the entire Plugin.cs including its shared calls, and configuration, fonts and localization files match their starting SHA-256 values. No common sources or links were recopied or edited.
- No live game, user screenshot directory or installed plugin was touched. Overlap handling was exercised with a synthetic sequence. Native hook timing and actual transfer between physical volumes remain unverified. The forced copy path ran on the same volume with real Windows file operations.

## 1.0.0.1 — 2026-11-23 JST

- Integrated the canonical StandardPluginInfo.cs and updated StandardPluginTabs.cs unchanged. One info instance belongs to the plugin window; the plugin declares an empty external-plugin dependency array and supplies a null info drawing callback. This is zero defined dependencies, not a claim that no plugins are installed. No invented dependency is declared for Dalamud or the FFXIVClientStructs library.
- Screenshot Sorter operates independently. The Information tab is completely hidden; the visible order remains Settings, Language settings, Support. Existing screenshot rules, folders, settings and persistence are preserved.
- 341 managed/filesystem checks pass; 2,447 native layout/localization/glyph/UI/lifecycle checks pass. Actual ImGui render reviewed: no Information tab. During settings/language/support navigation and 120 idle update/draw frames, installed-plugin catalog reads and installer opens both remain zero. Configuration commits remain zero until the explicit lifecycle flush. No added network or disk operations.
- Shared-source SHA-256: StandardPluginInfo.cs `4EFA3FE6F45B282105C24D83B9B18F8B10FD44EEE1B4BB9705941B46D55B68D7`; StandardPluginTabs.cs `D162E625B665B66AD89C5F72D22BBCAE3A99A8D6B50C0C8FFA67306A4CD60935`. Both match the project canonical files byte for byte. Shared originals and other plugin code were not edited.
- The UI test project emitted MSB3246 for its existing broad host-assembly references; test execution succeeded. Release build/package result is recorded in PUBLICATION_STATE.md. Live-game screenshot integration remains unverified, as documented below.

## 1.0.0.0

Date: 2026-11-04 JST. Original standalone plugin, authored by Roxyz0501. The task started as new independent development under this project's standalone policy. No upstream plugin repository was cloned or copied. Shared tabs are copied unchanged from the project template; selected first-party configuration/localization/font and offline rendering helpers are reused under the same author's MIT license.

## Verified locally

- Release build against installed Dalamud API 15 / .NET 10 SDK: zero compiler warnings and errors.
- 341 managed and Windows filesystem checks: eight rule combinations, completion ordering, failed/duplicate/stale/foreign captures, clock rollback, 30-second expiry, path validation, actual metadata-only handle rename, rename/copy collisions, forced copy path, content equality, pre-commit failure cleanup, committed-copy deletion failure, exclusive source locks, cancellation, queue stop/resume, settings backup/recovery/future version preservation, and seven complete dictionaries.
- 2,445 native layout, localization, glyph, rendered UI and lifecycle checks. Actual bundled ImGui runs in a background test process; seven settings screens and the language/support tabs render without foreground windows. All dictionary characters resolve across the four Noto Sans CJK regional font faces. Japanese/German settings and support renderings visually reviewed.
- Installed native `ScreenShot` size 0x288, `FileAccessPath` size 0x210 and screenshot path field offset 0x78 verified; synthetic unmanaged filename read checked. The screenshot schedule member pointer is supplied by installed FFXIVClientStructs, not an independently guessed signature.
- Canonical StandardPluginTabs SHA-256: 062372ECBF0030427BCDFE471592C6691CE3A3D3F8835A7438EA95C7763B25E9. Byte-identical to project template.
- Idle viewing and 120 actual UI/framework frames: zero configuration commits. Managed persistence fixture: 8 commits / 2,060 logical bytes for explicit initial save, merged edits, rotation and dispose. These are logical application bytes, not SSD physical write measurements. Initial settings resolution is saved at the next 60-second tick or lifecycle flush.
- Original 512x512 RGB PNG created from geometric drawing code; no external assets. Fonts and host game/Dalamud assemblies are not distributed. Release ZIP contains DLL, manifest, icon, MIT license and README only.

## Runtime boundaries and costs

The scheduling detour records the Group Pose flag and game UI-hidden flag before the original schedule call. The original is called exactly once with unmodified arguments. Only accepted calls with a non-null game completion callback are tracked. One pending capture is observed until the request flag is clear and the original callback has been consumed. The exact completed path is read from the native screenshot object; it must differ from the previous screenshot and be in that capture's native screenshot folder. Ambiguous, timed-out, unsupported, or failed captures remain untouched. No filesystem watcher or directory sweep exists.

Enabled idle operation performs a pending-state check per framework frame, with no disk IO or directory enumeration. Disabled operation has no screenshot hook. Every moved screenshot uses one exclusive source handle; same-volume movement is a no-overwrite metadata rename, without reading/writing image bytes. Cross-volume movement copies the image once using a 128 KiB buffer, flushes the completed copy, atomically publishes a non-overwriting destination name, then marks the exact opened source handle for deletion. A failure after destination commit retains both copies and is not retried. Cancellation before commit retains the source. A process crash during a cross-volume copy can leave an uncommitted `.screenshotsorter-*.tmp` file; the source remains. Such files are not automatically deleted on a later launch.

One worker, maximum 16 waiting operations, maximum 32 result messages, one current UI result. No network requests, business database or persistent screenshot history. No full-directory startup reads, no thumbnail/image analysis. Each file gets at most 3 attempts, delayed 500/1,000 ms; final failure stops future movement until explicit resume. Resume does not replay failed screenshots. Turning sorting off discards the pending native observation; already accepted worker operations can finish. Shutdown stops observation, cancels the worker, waits for its local-only completion, then flushes settings. A slow local disk can delay completion of the active synchronous OS IO call.

Configuration uses one locked writer, 60-second dirty-only saves, original-value suppression, validated temporary files, atomic replacement and the three newest valid backup generations. Logout, game shutdown, Dalamud unload and dispose flush changes. Future settings versions are read-only. Settings recovery preserves corrupt files separately. Screenshot movement requires no replay journal: uncertain jobs are never replayed on restart, and a committed destination exists before source deletion in the copy path.

Language precedence is saved selection, game ClientLanguage, public plugin-interface UiLanguage, English. No separate public launcher-language API is used. No game-data translations are produced. UI language changes are immediate and persistent on the scheduled/lifecycle saves.

## Not verified in a running game

Actual screenshot scheduling/signature resolution, first screenshot initialization, callback timing, Group Pose/UI-toggle behavior around a real frame capture, and game-native path contents require live-game validation. Native memory layout tests do not substitute for that. Cross-volume copy/deletion was exercised through the forced-copy branch on a single test volume; an actual second-volume transition was not exercised. No live screenshot folders, installed plugins or production settings were changed.

Suggested live check: choose an empty destination, enable sorting, take normal-UI/hidden-UI/Group Pose screenshots, immediately toggle UI after capture, repeat rapid captures, then verify the first moves and the protected cases stay. Check the screenshot image itself when sharing: the plugin does not inspect log or overlay pixels.

API evidence: [Dalamud IGameGui](https://dalamud.dev/api/api16/Dalamud.Plugin.Services/Interfaces/IGameGui/) and [ScreenShot struct documentation](https://ffxiv.wildwolf.dev/api/FFXIVClientStructs.FFXIV.Client.System.Photo.ScreenShot.html), cross-checked against the installed SDK XML and local corresponding source. The build target remains the installed API 15.
