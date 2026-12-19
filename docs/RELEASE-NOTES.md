# QuietCare v0.9.0-preview.1

**[Download QuietCare-Setup.exe](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/QuietCare-Setup.exe)** · [Native MSI](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/QuietCare.msi) · [SHA-256 checksums](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/SHA256SUMS.txt) · [Source archive](https://github.com/EhosanurRahmanRomi/QuietCare/releases/download/v0.9.0-preview.1/QuietCare-source.zip)

Windows 10 and 11 x64 · Unsigned preview · Self-contained .NET runtime

![Live bar with CPU and GPU power and temperatures](https://raw.githubusercontent.com/EhosanurRahmanRomi/QuietCare/v0.9.0-preview.1/docs/images/mini-monitor.png)

## A customizable floating monitor

Choose **Customize** in the app header or right-click the bar and select **Customize monitor**. Changes appear in a live preview and save locally.

- **27 readings across 10 groups.** Show CPU and GPU load, watts, temperatures and clocks, RAM, VRAM, fans, battery, network, storage, video engines and Windows GPU activity. Turn readings on individually and rearrange the groups.
- **Five presets.** Start with Classic for Windows counters, Essentials for everyday use, Power & heat for thermal checks, Editing for video workloads or Battery for charge and discharge.
- **Four layouts.** Choose Strip, Stack, Tiles or Minimal. Adjust font family, 9–40 px text, bold, shadow, labels, spacing, padding, corners and outline. The bar adapts to the available screen space.
- **Five palettes and custom colors.** Choose Aurora, Ice, Sunset, Mono or Paper. Set colors with a picker or hex values. Adjust text and background opacity independently.
- **Desktop controls.** Lock the bar, keep it above other windows, pass clicks through, hide shortcuts or reset its position. Set refresh from 100 to 10,000 ms, choose °C or °F, adjust precision and configure sign-in. Use the tray menu to reopen the editor when click-through is enabled.
- **Optional fan monitoring.** Choose **Readings → Cooling → Allow fan readings** on a compatible Lenovo laptop. Windows asks for approval for the session. The helper reads RPM and makes no changes to fan curves. Turning off both fan readings or exiting stops it.

![Floating monitor editor with live readings](https://raw.githubusercontent.com/EhosanurRahmanRomi/QuietCare/v0.9.0-preview.1/docs/images/monitor-editor.png)

## Install or upgrade

1. End any active Focus session. Select **Exit** from the QuietCare tray icon before running setup.
2. Run **QuietCare-Setup.exe**. Leave sign-in enabled to open just the monitor when you log in. The separate MSI is an alternative for package management. Install only one.
3. Open **Mini monitor → right-click the bar → Customize monitor** to choose your readings. The lightning button runs RAM Boost and the chevron opens details.

**Sensor requirements.** Classic works with Windows alone. For chip watts, temperatures and other hardware channels, keep HWiNFO64 running with the relevant gadget outputs enabled. HWiNFO64 is a separate download. Missing or stale readings show a dash. Battery watts show the net flow into or out of the battery. Total laptop and wall power are unavailable.

## Verification

The local Windows build passed 140 core checks, 27 Boost checks and 28 monitor checks, including live readings on a Lenovo LOQ and read-only fan access. An in-place upgrade from 0.8.1 was tested. Hardware support varies. Sign-in registration was checked without a reboot.

[Layout gallery and presets](https://github.com/EhosanurRahmanRomi/QuietCare/blob/v0.9.0-preview.1/README.md#make-the-monitor-yours) · [Sensor setup](https://github.com/EhosanurRahmanRomi/QuietCare/blob/v0.9.0-preview.1/docs/FLOATING-MONITOR.md) · [Installation](https://github.com/EhosanurRahmanRomi/QuietCare/blob/v0.9.0-preview.1/docs/INSTALLATION.md) · [Test scope](https://github.com/EhosanurRahmanRomi/QuietCare/blob/v0.9.0-preview.1/docs/VALIDATION.md) · [Changes since 0.8.1](https://github.com/EhosanurRahmanRomi/QuietCare/compare/v0.8.1-preview.1...v0.9.0-preview.1)
