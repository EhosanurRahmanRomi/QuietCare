# QuietCare

A small, customizable Windows monitor for CPU, GPU, memory and power, with Focus sessions, PC maintenance and startup alerts in the same app.

**[Download QuietCare for Windows x64](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/QuietCare-Setup.exe)** · [Release notes and checksums](https://github.com/EhosanurRahmanRomi/QuietCare/releases/tag/v0.9.0-preview.1) · [Install or upgrade](docs/INSTALLATION.md) · [Monitor guide](docs/FLOATING-MONITOR.md)

**v0.9.0-preview.1** · Windows 10 and 11 · Unsigned preview · .NET runtime included

![Live desktop strip showing separate CPU and GPU usage, watts and temperatures, followed by RAM](docs/images/mini-monitor.png)

## Make the monitor yours

Open **Customize** beside **Mini monitor**, or right-click the bar and choose **Customize monitor**. The preview updates as you work. Select a preset, switch individual readings on or off and use the arrows to reorder groups.

![QuietCare monitor editor showing the Essentials preset and live sensor values](docs/images/monitor-editor.png)

The editor and strip above show live readings from one test laptop. The four layouts below use the same sample values to make them easy to compare.

| Layout | Example |
| --- | --- |
| **Strip** · single row | ![Horizontal strip](docs/images/monitor-strip.png) |
| **Stack** · narrow spaces | ![Vertical stack](docs/images/monitor-stack.png) |
| **Tiles** · tinted groups | ![Three tinted tiles](docs/images/monitor-tiles.png) |
| **Minimal** · compact labels and values | ![Minimal bar](docs/images/monitor-minimal.png) |

### Choose what to display

| Preset | Readings |
| --- | --- |
| **Classic** | Windows CPU usage, busiest GPU engine and RAM. Works without extra software. |
| **Essentials** | CPU usage, package power and temperature, GPU core load, board power and temperature, and RAM. |
| **Power & heat** | CPU and GPU watts with temperatures in parentheses. |
| **Editing** | CPU usage and temperature, GPU load, watts and temperature, RAM, allocated VRAM, video decode and encode. |
| **Battery** | CPU and GPU watts and temperatures, battery level, net charge or discharge rate and power source. |

There are **27 selectable readings** across ten groups. You can add fan RPM, effective CPU clock, GPU clock, memory availability, VRAM temperature, battery wear, network speeds, drive temperature and disk activity. [See sensor names, requirements and fan permissions](docs/FLOATING-MONITOR.md#reading-sources).

- **Appearance** lets you choose an installed font, 9–40 px text, bold values, shadows, labels, spacing, padding, corners and outline. Adjust text opacity from 30–100% independently of background opacity from 0–100%.
- **Colors** offers Aurora, Ice, Sunset, Mono and Paper. Use the picker or enter `#RRGGBB` for the background, text and individual groups.
- **Behavior** sets refresh intervals from 100 to 10,000 ms, Celsius or Fahrenheit, decimal precision, position lock, always on top, click-through, shortcut buttons, sign-in and RAM Boost exclusions.
- **Undo changes** restores display preferences from when you opened the editor. Position and Windows sign-in changes are separate. Settings save automatically on this PC.

## Install and use

1. **Upgrading?** End any Focus session and choose **Exit** from the QuietCare tray icon. Run [QuietCare-Setup.exe](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/QuietCare-Setup.exe) for your Windows account. Setup includes the native MSI and runtime. No separate SDK is needed.
2. Leave **Start the mini monitor when I sign in to Windows** selected to see the bar at sign-in without opening the workspace. Use **Mini monitor** or the **QuietCare Performance Monitor** Start menu shortcut to bring it back.
3. Drag the readings to move the bar. The lightning button runs RAM Boost immediately. The chevron expands details. If clicks pass through, use the tray icon to reopen settings and **Behavior → Move to top right** to reset the position.
4. For CPU and GPU power or temperature, run HWiNFO64 in sensors mode and enable gadget output for the desired channels. HWiNFO64 is optional and installed separately. Choose **Classic** for a Windows-only setup.
5. To use the other tools, open **Overview → Start care** or choose **Focus mode**, **Memory**, **Protection**, **Storage**, **Startup** or **Toolbox**. Closing the main window leaves the tray and monitor running. **Exit** stops them.

[Installation and removal](docs/INSTALLATION.md) · [Validation](docs/VALIDATION.md) · [Security](SECURITY.md) · [Source and licenses](THIRD-PARTY-NOTICES.md)

## Windows workspace

![QuietCare Overview in dark mode with sample care results](docs/images/care-hub.png)

[Light theme](docs/images/care-light.png) · [Smart Care in progress](docs/images/smart-care-steps.png) · [Focus mode](docs/images/focus-mode.png)

The Overview and Smart Care screenshots show labeled demonstration results in the actual Windows interface. No cleanup or scan was run to capture them.

| Area | Behavior |
| --- | --- |
| Focus mode | Timed or open-ended foreground-app priority, eligible background priority reduction, optional Windows Do not disturb, keep awake and temporary update policies; owned changes restored at the end |
| Performance monitor | Configurable native strip, stack, tiles or minimal layout with power, temperatures, cooling, memory, battery, disk, network and video readings |
| Smart Care | One click checks live conditions, cleans old junk, trims idle memory when useful, reviews startup changes, runs a due Defender quick scan and performs due Windows drive optimization when on power and the PC is not busy; live steps, Stop, persisted results |
| RAM Boost | Expanded idle-app check, up to 24 accepted trims (32 under high memory pressure); protects foreground work, audio, system and excluded processes; reports actual available-RAM change and per-process outcomes after a three-second follow-up |
| Safe junk cleanup | One click scans, revalidates and permanently removes eligible old temporary files and closed-browser disposable caches; live status and result counts |
| Advanced cleanup | Category previews with approved-file identity checks and recoverable quarantine; restore and explicit permanent deletion in Recovery |
| Virus checking | Starts the installed Microsoft Defender quick or full scanner through Windows UAC; displays actual exit status and links to Protection history |
| Disk optimization | Runs the Microsoft-signed Windows optimizer with `/O`, letting Windows choose the media-appropriate operation |
| Startup manager | Registry, startup folders, logon/boot tasks and automatic-service inventory; reversible current-user sign-in toggles with backups |
| Startup alerts | Persisted baseline and change history; registry/folders every 30 seconds, tasks/services every 5 minutes while running; Windows tray notifications |
| Services | State, startup type, executable and host-memory inventory; privileged changes use the Windows Services console |
| Installed apps | Inventory and Windows Installed Apps management; registry uninstall commands are not executed automatically |
| File tools | Disk tree/treemap, SHA-256 duplicates, large files, log finder and folder comparison |
| Maintenance | Restricted DNS-cache flush and Windows component cleanup; registry inspection is read-only |
| Updates | Manual GitHub release check and release notes; downloads and replacement remain manual |

See [automatic-care rules](docs/SMART-CARE.md) for the exact thresholds, exclusions and per-tool behavior. Smart Care uses local decision rules, not an external AI model. It starts only when clicked.

## UI and resource use

The workspace uses compact settings rows, a separate Focus timer/action panel, and clearer Overview, Memory, Protection and Storage pages. Idle progress animation is stopped, inactive Focus checks back off, and session inventory is batched. [GitHub references and implementation decisions](docs/UI-PERFORMANCE-REVIEW.md) · [Measured scope](docs/VALIDATION.md).

## Focus mode

![QuietCare Focus mode](docs/images/focus-mode.png)

A dedicated workspace with remembered options, minutes/hours or Until I end it, real status and recovery. It preserves open tabs/projects and keeps the mini monitor available. Windows still needs resources; Focus does not promise exclusive CPU/GPU/RAM. [Behavior](docs/FOCUS-MODE.md) · [GitHub source review](docs/FOCUS-SOURCE-REVIEW.md).

## Defender controls

Protection now includes **Keep real-time scanning off**, **Restore protection**, **Lower scan CPU** and **Restore scan settings**. Changes require Windows administrator approval and a separate confirmation. The persistent local off policy is available on supported unmanaged Windows editions when Tamper Protection is already off. Actual Windows state is checked after each request; no tamper bypass or background enforcement is used. [Behavior and limitations](docs/DEFENDER-CONTROLS.md).

## Reading the numbers

Windows supplies CPU busy time, physical memory, network and disk throughput, battery level and power source. CPU busy time can differ from Task Manager’s frequency-adjusted utility. **Overview** and **Classic** use the busiest Windows GPU engine across adapters. **Essentials** uses the discrete GPU core load reported by HWiNFO64. During playback the video decoder can be busy while core load stays low.

**Battery watts** measure net charging or discharging. A plugged-in battery holding its charge can read 0 W. CPU and GPU watts measure those components separately. QuietCare cannot infer total laptop or wall power by adding them.

A **—** means a reading is missing, unsupported or stale. Check the [exported sensor names](docs/FLOATING-MONITOR.md#reading-sources), units and HWiNFO64 polling interval. QuietCare discards feeds older than 15 seconds. Increasing display refresh cannot make a sensor sample faster. For compatible Lenovo hardware, **Readings → Cooling → Allow fan readings** starts a read-only helper with Windows approval for that session.

## Limits that matter

- RAM Boost trims eligible **resident working sets**. It does not close tabs or free their allocations. Memory can return when an app uses it; a reduction is not guaranteed.
- Automatic cleanup has a seven-day age floor, skips running browsers and excludes session/offline data. It targets disposable caches, not documents or installed programs. Advanced developer-cache removal can require downloads or rebuilds.
- Automatic cleanup permanently deletes its own approved junk. Advanced cleanup moves files to Recovery, which does not reclaim their disk space until you explicitly delete them there.
- Defender provides malware detection and remediation. QuietCare does not contain an independent antivirus engine. A successful scanner exit is not a guarantee that a PC is malware-free. Antivirus/optimization progress shows real stages and elapsed time, not an invented percentage.
- Startup alerts cover the enumerated locations, not every persistence mechanism. Changes are checked while the app runs, not continuously while it is closed. First scans establish a quiet baseline. Windows notification settings can suppress balloons; history is retained locally.
- Service, scheduled-task and system-wide startup changes use Windows tools. Current-user sign-in items can be toggled in the app. No blanket service disabling, driver installation, registry repair or global memory-list purge is performed.
- Disk analysis is bounded to 250,000 tree items per scan and reports a partial-tree limit. Cleanup previews stop at 200,000 candidates before authorizing changes.
- This is an unsigned preview. It has fixture, render and short live-monitor evidence; broad hardware coverage and full native interaction acceptance remain incomplete. See [validation scope](docs/VALIDATION.md).

## Source, build and test

Requires the **.NET SDK 10.0.405** on Windows. Dependencies are locked to NuGet.org and signed-package verification is required.

```powershell
dotnet restore src/Cleaner.App/Cleaner.App.csproj --locked-mode
dotnet build src/Cleaner.App/Cleaner.App.csproj -c Release --no-restore
# Use a fresh empty directory for each fixture run:
dotnet run --project tests/QuietCare.Regression -c Release -- ./work/core-fixtures
dotnet run --project tests/QuietCare.BoostRegression -c Release -- ./work/boost-fixtures
dotnet run --project tests/QuietCare.MeterTests -c Release -- ./work/meter-fixtures
```

[`build.ps1`](build.ps1) publishes the self-contained application. [`installer/build-installer.ps1`](installer/build-installer.ps1) packages the MSI and setup EXE using Python 3.12 and the Windows .NET Framework compiler; neither is required on the user’s PC. Runtime extraction on first launch needs additional disk space; download size and runtime memory are different measurements. The payload includes .NET 10 and WPF.

The starting application is an attributed [PowerClean](https://github.com/fgilde/PowerClean) derivative. BCUninstaller startup-state handling is adapted with its Apache-2.0 notice. The other reviewed repositories informed design and policy choices; their engines were not combined or silently bundled. See the [original source comparison](docs/SOURCE-REVIEW.md) and the [four-project Focus review](docs/FOCUS-SOURCE-REVIEW.md), including the attributed optional QuietHours interface.

Application settings, local startup commands, logs and recovery metadata are stored under `%LOCALAPPDATA%\QuietCareNext`. They stay on the PC. The optional release check contacts GitHub only when clicked. [Privacy and security details](SECURITY.md).
