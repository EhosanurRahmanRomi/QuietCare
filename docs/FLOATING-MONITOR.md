# QuietCare floating monitor

Open **Customize** beside **Mini monitor** in QuietCare, or right-click the floating strip and choose **Customize monitor**. You can also launch `QuietCare.Next.exe --tray --monitor-settings` to bring the editor forward without opening the full workspace. The tray menu remains available in click-through mode.

![Strip layout with sample readings](images/monitor-strip.png)
![Stack layout with sample readings](images/monitor-stack.png)
![Tiles with sample readings](images/monitor-tiles.png)
![Minimal layout with sample readings](images/monitor-minimal.png)

These examples use synthetic readings from the renderer tests. The editor preview uses your live readings.

## Controls

- **Readings** has five presets, individual switches and group order arrows. Essentials shows CPU usage, package watts and temperature, discrete GPU load, board watts and temperature, and RAM. Classic uses Windows CPU, busiest graphics engine and RAM.
- **Appearance** controls Strip, Stack, Tiles and Minimal layouts, installed font family, size from 9 to 40 pixels, bold values, text shadow, labels, text opacity, background opacity, spacing, padding, corners and outline. Zero background opacity leaves a 1/255 hit surface for dragging. Large layouts wrap or scale down to fit the display.
- **Colors** has five palettes, a system color picker and editable #RRGGBB values. Hide labels to color the values by group.
- **Behavior** controls refresh, position lock, click-through, always-on-top, sign-in, shortcut buttons, Celsius or Fahrenheit, decimal places and RAM Boost exclusions. Use the tray menu to exit.
- Drag the readings to move the strip. The lightning button runs RAM Boost. The chevron opens details. Changes save locally. Undo restores the preferences from when the editor opened, excluding position and Windows startup registration.

## Reading sources

Windows supplies CPU busy time, physical memory, AC status, battery percentage, aggregate disk and network speeds and the optional busiest GPU engine across adapters. The latter can differ from the discrete GPU's core load, particularly during decode or playback.

For chip readings, keep HWiNFO64 running in sensors mode and enable the gadget output for the channels you want. QuietCare reads the current user's local HWiNFO64 VSB data. It does not install HWiNFO, change its license settings, require shared memory, or bundle a kernel driver. Values older than 15 seconds, unavailable sensors and invalid units show a dash. The source has its own polling interval. A faster display interval cannot speed up the sensor hardware.

| Source | Channel names |
| --- | --- |
| Intel CPU | CPU Package Power, CPU Package under DTS, Average Effective Clock |
| Discrete GPU | GPU Core Load, GPU Power, GPU Temperature, GPU Clock, GPU Memory Allocated, GPU Memory Junction Temperature |
| Video engines | GPU Video Decode 0 Usage and GPU Video Encode 0 Usage |
| Drive | Drive Temperature under S.M.A.R.T. |
| Battery | Charge Rate and Wear Level |
| Fans | CPU Fan and GPU Fan, when exported as RPM |

Battery power is the net rate into or out of the battery. A connected charger can show 0 W when the battery is holding charge. Neither this value nor the sum of the component readings measures wall power.

For supported Lenovo laptops without exported fan data, choose **Readings → Cooling → Allow fan readings**. Windows will request approval for a separate copy of the same executable. The helper only reads two Lenovo WMI values, reports RPM through an anonymous-impersonation local pipe and exits on disconnect. It sets no fan curves, power limits, services or scheduled tasks. Selecting fan fields persists, authorization does not. Stop the reader from Cooling, turn both fan switches off, or exit QuietCare.

## Verification

The `tests/QuietCare.MeterTests` console project uses an isolated settings directory, validates missing and invalid readings, checks layout sizing and saves rendered examples. Pass an empty output directory as its first argument. Optional `--loq` requires a live configured sensor feed. Use `--loq --fans` on a self-contained published test build to include the elevated read-only Lenovo check. The main app's `--monitor-smoke <directory>` records live samples and captures the bar and settings with independent state.
