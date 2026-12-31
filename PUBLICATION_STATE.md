# Publication state — Screenshot Sorter

## 2027-01-01 — Screenshot Sorter 1.0.0.3

- [Release](https://github.com/Roxyz0501/ScreenshotSorter/releases/tag/v1.0.0.3) and [ZIP](https://github.com/Roxyz0501/ScreenshotSorter/releases/download/v1.0.0.3/ScreenshotSorter-1.0.0.3.zip). Source/tag ea8bd10ea6a902cedbce2fbed8deed276f5cab64. Anonymous HTTP 200 for repository, PNG icon and ZIP. The 76,925-byte download matched the local ZIP by SHA-256 6B221CFB5795083969ACA3DE8322D7BF5747854679B1F04BF8173BD01C04FDBA. Verified all five entries and DLL version.
- [Shared index](https://github.com/Roxyz0501/DalamudPluginRepo/commit/750ec93bc356d53883da01cd9b3066d0b542065d) changed only ScreenshotSorter using the latest blob 97c142fd0f93879b6a8c43177e818f3151da0b4c and preserved 24 other entries. Verified the same InternalName, version, bilingual Punchline and Description in published source, downloaded ZIP, pinned index and normal main after cache refresh. Verified all three asset URLs.
- Added the seven-language Commands tab directly after Settings, followed by Language settings and Support. No dependencies or subcommands. The isolated ImGui clipboard received exactly /screenshotsorter. All three standard source files matched the originals by SHA-256.
- [Validation](https://github.com/Roxyz0501/ScreenshotSorter/blob/ea8bd10ea6a902cedbce2fbed8deed276f5cab64/VALIDATION.md) passed 394 managed and filesystem checks and 2,555 UI and lifecycle checks. Clean Release build had zero warnings and errors. The UI fixture retains its MSB3246 warning. Live FFXIV and the OS clipboard were not tested.

## 1.0.0.2 — 2026-12-12 JST

- Published [Release](https://github.com/Roxyz0501/ScreenshotSorter/releases/tag/v1.0.0.2) and [ZIP](https://github.com/Roxyz0501/ScreenshotSorter/releases/download/v1.0.0.2/ScreenshotSorter-1.0.0.2.zip) from commit 1f92a5191a24b4cd0c54cf89ba6b8b193962da9e. The release is public and marked stable. The v1.0.0.2 tag resolves to this commit.
- The repository, PNG icon and anonymous ZIP download returned HTTP 200. The 73,019-byte ZIP matches both the local file and the GitHub asset digest. SHA-256 81FDE961B0CBA1284B204A19EF3CE6F7A0B6473B721F07D6B933B182B67920C6. Verified all five files including the DLL and API 15 manifest with version 1.0.0.2, RepoUrl and IconUrl.
- [Shared index](https://github.com/Roxyz0501/DalamudPluginRepo/commit/d55f0e150097f01d745c938300e180a7ab717392) updated only ScreenshotSorter, preserving all 18 other entries from blob 02f209e7b8f10128ca304ebf64ccf4f44df1bfb0. The connector and anonymous pinned URL confirmed the update. The ordinary raw main URL initially returned cached 1.0.0.1. A subsequent anonymous check at 11:54 JST returned HTTP 200, version 1.0.0.2 and matching installation, update, testing, repository and icon URLs.
- The median idle update took 16.0 ns instead of 27.4 ns with zero observed process I/O in both runs. The warmed copy path allocated 3,664 instead of 267,680 bytes per 262,161-byte synthetic file. Eight copies used 24 reads instead of 32 and retained 24 writes. See [measurements](https://github.com/Roxyz0501/ScreenshotSorter/blob/1f92a5191a24b4cd0c54cf89ba6b8b193962da9e/VALIDATION.md) for conditions and limitations.
- All 394 managed and filesystem checks and 2,447 UI, layout, language and lifecycle checks passed. Clean plugin Release build had zero warnings or errors. The separate UI fixture retains the existing MSB3246 reference warning. Real FFXIV capture timing and physical cross-volume movement remain unverified.
- SHA-256 values matched the initial snapshot for all four shared template files, both local standard source copies and the complete Plugin.cs including its shared calls. No changes to the configuration store or move queue. Installed files, settings and existing screenshots were untouched.

## 1.0.0.1 — 2026-11-23 JST

- Release: https://github.com/Roxyz0501/ScreenshotSorter/releases/tag/v1.0.0.1
- Source/tag: ef4b4434b72d5d835020b27311026980718be5ce.
- ZIP: 72,544 bytes; SHA-256 31A1E95CDEA3AD404E83129DC9986A68F2F71E593F52B441CBB36B9CCE6EA79F. Anonymous public download matches local package. Repo/icon HTTP 200, image/png; packaged manifest and URLs verified at 1.0.0.1.
- Shared index commit: 9f8dd9f7236dde3b8eb1b5b6cf8d6a21666822e7. Only ScreenshotSorter changed; the other 17 entries from the immediately preceding version are preserved. Connector, anonymous pinned index and cache-separated main URL verified at 1.0.0.1. Ordinary raw main initially returned cached 1.0.0.0; the final ordinary-URL check returned HTTP 200 and version 1.0.0.1.
- Canonical StandardPluginInfo.cs and StandardPluginTabs.cs copied byte-for-byte. One info instance and empty external dependency definition; null drawer hides the Information tab entirely. No dependency means no catalog scan or installer action. Settings/language/support remain available.
- Clean Release: zero warnings/errors. 341 managed/filesystem and 2,447 native/UI/lifecycle checks passed. UI fixture had an existing MSB3246 host-reference warning. No additional runtime network, directory scans, catalog reads, or configuration writes. Shared canonical files and other plugin source files were not changed.
- Live-game integration remains unverified. Installed DLL, live screenshot folders and production configuration untouched. Details and canonical hashes: VALIDATION.md.

## 1.0.0.0

- Published 2026-11-04 JST: version 1.0.0.0, Dalamud API 15, author Roxyz0501.
- Classification at start: new standalone plugin; FFXIV built-in screenshots only.
- Repository: https://github.com/Roxyz0501/ScreenshotSorter
- Release: https://github.com/Roxyz0501/ScreenshotSorter/releases/tag/v1.0.0.0
- Source/tag commit: d8a5ea3c4daf154a520b0c75e44c22ca770e4019.
- Asset: ScreenshotSorter-1.0.0.0.zip, 65,512 bytes, SHA-256 285ABD609DA8406DB02377858230F22D0480702413463FA5DB24CA7843E7CEDB.
- Shared index commit: 924e66d53a21108a8efcb024b043616291099257. Normal main URL and pinned URL both return 1.0.0.0; all other 15 entries unchanged.
- Anonymous public repository and icon: HTTP 200; icon content type image/png. Anonymous release ZIP matches local ZIP by SHA-256. Packaged manifest retains RepoUrl, IconUrl and version.
- Verification: clean Release, 341 managed/filesystem checks and 2,445 native layout/localization/glyph/UI/lifecycle checks pass. See VALIDATION.md for measured costs and limits. Live-game capture remains unverified; no installed DLL, production settings or existing screenshot folder was modified.
- Runtime rule: move only when outside Group Pose AND the game UI is visible. Capture-time state is retained through save completion. Existing screenshots are not scanned. No image-content analysis.
- Source/index published through the connected GitHub integration. Unsupported repository creation and Release/asset operations used the verified standard Roxyz0501 GitHub CLI route.
