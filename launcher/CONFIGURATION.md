# Configuration

Use Settings for controller preferences and Windows startup.

```ini
Executable=C:\Program Files\Native Instruments\Maschine 3\Maschine 3.exe
Arguments=
HoldMilliseconds=350
StandbyAction=Wake
StandbyLed=true
StandbyBrightness=Dim
EnableClose=true
CloseHoldMilliseconds=2000
PauseWhenDawRunning=true
DawProcesses=Ableton Live*;FL;FL64;FL (scaled);FL64 (scaled);FL (compatible memory);reaper;Cubase*;Nuendo*;Studio One;Bitwig Studio;ProTools;Cakewalk;Sonar
```

| Setting | Meaning |
| --- | --- |
| `Executable` | Absolute `.exe` path for the optional Launch action. Environment variables are accepted. |
| `Arguments` | Optional command-line arguments. |
| `HoldMilliseconds` | Standby button hold time: 200-10000 ms. |
| `StandbyAction` | `Wake` (default) turns the controller on; `Launch` starts `Executable`. Also available under **Settings**. |
| `StandbyLed` | Enable or disable the standby light and Vegas animation. |
| `StandbyBrightness` | Hardware brightness level: `Dim` (default), `Normal`, or `Bright`. |
| `DisplayDim` | Minimum OLED contrast when `true`; normal contrast when `false` (default). Also controlled by **Mikro MK3 > Dim** in the tray. |
| `EnableClose` | Allow normal close requests for the configured application. |
| `CloseHoldMilliseconds` | Exit hold time: 1000-10000 ms. |
| `PauseWhenDawRunning` | Pause launcher standby for listed DAWs when `true` (default). Controller access uses its own ownership checks. |
| `DawProcesses` | Process names separated by `;`. A trailing `*` matches a prefix. Names are case-insensitive; `.exe` is optional. An empty list disables DAW blocking. |

To add a DAW, copy its executable name from Task Manager's **Details** tab into `DawProcesses`.

**Controller standby** saves `ControllerStandby` independently of `AutomaticallyConnectLive`. Both are available in the app. The legacy `EnableAbleton` setting is read when `ControllerStandby` is absent. Per-controller playing preferences remain in `devices.ini`.

For setup, controller controls and the tray menu, see the [launcher guide](README.md).

Clock, contrast, Fixed Velocity and layout settings are also saved per serial in `devices.ini`. Existing `companion.ini` values supply defaults for older or new device entries. Use Settings to adjust the current controller.
