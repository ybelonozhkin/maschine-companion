# Platform hosts and a macOS port

## Starting from a clean checkout

The repository contains the production Engine, Android personal beta, shared
Live coordinator/protocol and a shared interface-text/help library. A macOS application has not been implemented or
validated. Cloning this repository on a Mac supplies the shared coordinator and
music code needed to implement its native adapters.

Use the .NET SDK selected by `global.json` and Python 3.9+. On Apple silicon,
prefer the native ARM64 SDK. From the checkout, run:

```sh
python3 scripts/check_portable.py
```

This restores locked dependencies, builds the actual Engine, Live and Localization
DLLs, replays Mikro
input, checks music/ownership/output behavior and the Live wire protocol, then
runs Python script tests. It requires no controller, NI installation, Live,
Windows SDK, PowerShell or Android workload. The matching SDK-only solution is
`DeluxeMikroManager.Portable.slnx`. It writes only ignored build
outputs and test temporary files. Network access is needed for uncached NuGet
packages. Do not use the root Windows solution as the Mac bootstrap command.

The source tree, notices, fixtures, font tables and package locks are sufficient
for these checks; local `bin`, SDK installations, diagnostic captures and other
checkouts are not inputs. Fonts are already generated and do not
require regeneration on a new machine. New product hosts belong in this repository alongside the shared code.

## Ownership of code

| Location | Responsibility | Reuse on macOS / Android |
| --- | --- | --- |
| `src/Engine/Music` and `Application/BasicController.cs` | Notes, layouts, Arp, clock, Step, recording, undo | Same project, no copied sequencer |
| `src/Engine/Mikro` | Input decoding, USB normalization, OLED pixels/reports, panel ordering | Shared; host supplies physical I/O and Unicode fallback |
| `src/Engine/Application` | Flash, intentional power hold, controller ownership barriers | Shared policy; hosts decide lifecycle and provide adapters |
| `src/Engine/Persistence` | Validated musical settings and atomic MIDI backups | Shared format; host chooses writable/private/export locations |
| `src/Live` | Full controller coordinator, feedback, session lease, MIDI commands and screen decisions | Same coordinator with native desktop adapters; Android currently uses Engine only |
| `src/Localization` | Shared CSV, language fallback, platform copy and embedded help | Same DLL or generated native JSON; host owns native UI and preference storage |
| `integrations/ableton/Deluxe_Mikro_Manager` | One Remote Script | Retain one script; verify on each desktop Live installation |
| `apps/Windows` | WinForms, WinMM/MIDI Services, HID, NI IPC, workers and LivePlatform composition | Windows-specific adapters/reference implementation |
| `apps/Windows.Settings`, `src/WindowsShell` | WinUI 3 settings/help and local typed IPC | Windows-only shell; no reference from Engine, Live or Android |
| `apps/Android` | USB Host, MIDI service, notification/lifecycle, Canvas fallback, MediaStore | Existing native host; retains direct Engine reference |
| Future `apps/macOS` | CoreMIDI, HID, native UI/lifecycle and NI adapter | Implement and test on Mac |

Portable classes currently retain their existing global C# type names. Changing
namespaces, endpoints or settings formats is a separate migration, not a port
prerequisite. Windows packages include Engine, Live and Localization. Android includes
Engine and Localization via normal project references and does not require Live.

## Shared coordinator and native adapters

All six `AbletonIntegration` partial files now live together under
`src/Live/Controller`. Windows uses that production DLL through
`WindowsLiveController.Create`; the coordinator contains no WinForms, WinMM,
GDI, Windows service/IPC or process enumeration. Headless portable tests drive
its actual state machine with loopback feedback and controlled time.

Implement `LivePlatform` inside `apps/macOS` and pass it to the shared
`AbletonIntegration` constructor. Its required adapter surface is already used
by Windows, rather than being a speculative alternative implementation:

| Adapter | Host responsibility |
| --- | --- |
| `LiveMidiOutput` | Endpoint creation/open/close, notes/expression lifetime and delivery of inherited Live MIDI commands |
| `CreateNoteRepeat` / `CreateBasicController` | Host worker that pumps the shared musical objects; own wakeups and timing precision |
| `ILiveRefreshTimer` | Serialized 15 ms feedback callbacks while Enabled; stop/dispose safely |
| `ILiveClockInput` | Enumerate/open selected input, forward short MIDI clock messages, Stop/reopen, final Dispose |
| `ILiveActivityInputs` | Observe configured instrument note activity and drain queued strikes |
| `CreateOwnership` / `NativeApplicationRunning` | Safe host NI environment/serial/permission adapters and native-app veto |
| `WritePanel` / `RenderScreen` | Physical report I/O and host font fallback around the shared OLED rasterizer |
| `ILiveBrowserOutput` | Optional logical browser navigation through the host accessibility/UI API; disabled by default |
| Optional `ILiveTime` | Monotonic time for deterministic tests or host-specific epoch alignment; production default uses Stopwatch |

The coordinator owns the adapters and optional supplied ownership. Return fully
constructed adapters; clean up any partial acquisition if a factory itself
throws. The coordinator releases previously acquired resources on startup
failure, then preserves the original error. Normal shutdown attempts all
cleanup even after an adapter fails. Clock-input Stop releases its current port
for later reopening; Dispose ends the adapter's lifetime.

Native-app observation, report writing and rendering can run on the panel worker;
they must be safe outside the UI thread. MIDI delivery must accept calls from
music workers as well as the serialized controller context. Keep UI-only APIs
inside the host and marshal those optional actions there.

Select writable settings/backup directories in the host. `DeviceSettingsCodec` supplies one validated, versioned musical-settings mapping.
Windows INI uses it; Android stores its invariant document beside legacy
preferences. Persist language separately and choose native export/private data
locations rather than copying Windows paths. Default feedback
port, MIDI endpoint names and script identifiers stay compatible. Browser
command numbers are protocol identifiers, not permission to send global OS
keystrokes. A missing browser capability leaves musical controls available.

Keep normal input, ownership transitions and controller state serialized.
Existing music state/Pump must run on a host worker, not an AppKit/Android UI
timer. Supply monotonic time, measure scheduling jitter and balance all note and
pressure releases on pause, detach, ownership loss, shutdown and sleep. LED/OLED
work can replace obsolete pending frames; note on/off and clock events cannot
be discarded by that policy. Cancel old output generations before releasing or
handing over the device. A held input stays suppressed until physical release
after a handover.

## Mac implementation order

1. Run the shared checks on the actual Mac and record macOS version, CPU,
   SDK and Live version. Select the supported OS/CPU baseline using that host.
2. Add an opt-in headless Mac smoke host with public CoreMIDI and IOHID APIs:
   discover Mikro, verify serial and report-ID framing, render the existing
   OLED/LED reports and send captured notes into a virtual MIDI endpoint. Use
   existing report decoding; validate any host report-prefix differences here.
3. Connect `BasicController`, shared clock/Step/Arp, settings and automatic MIDI
   backup. Verify callbacks, detach/reconnect, shutdown, sleep/wake and timing
   before relying on UI feedback. Mac data belongs in per-user Application
   Support; user MIDI exports belong in an appropriate user-owned location.
4. Implement safe NI environment observation and a macOS NI transport where
   available. Reuse the shared permission/serial gate, not Windows named-pipe
   or service-control code. An unknown/unimplemented adapter must report
   Unknown/Blocked, not pretend NI is absent. Resolve research boundaries under
   AGENTS.md before exploring undocumented vendor interfaces. A USB-only proof
   and compatibility with an installed NI stack are separate acceptance steps.
5. Compose the existing shared coordinator with concrete Mac adapters. Install the
   same Python script in the Mac User Library with backup/rollback, retaining
   its passive-manager-absent behavior. Test Live integration on/off, Maschine
   track selection and feedback expiry, including held notes and local playback.
   Readiness comes from script messages; process observation is auxiliary.
6. Add the native menu-bar/settings/help shell. A small .NET macOS/AppKit host
   is a starting option compatible with the existing C# libraries; assess it on
   the real host before committing to a UI framework. The Windows WinUI shell is
   separate and is not a macOS dependency.
   Package/sign/notarize and validate permissions/startup on a clean Mac before
   distribution. Native API access does not establish App Store sandbox approval.

No signing keys, SDKs, certificates, user settings or controller data are needed
in source Git. A local unsigned smoke app and a distributable signed/notarized
product are different milestones. An agent can execute the build/test loop;
macOS permission prompts, account/signing decisions and physical audio/touch
acceptance can still require the user.

## Android continuity

The tablet beta consumes the real Engine project. The shared-library work keeps its service, USB/MIDI loops, renderer, package
identity and signing setup. Language is stored in separate app preferences;
musical settings migrate to the shared codec with legacy-read fallback. Standby/Live UI changes on Windows are not
automatically Android features. Existing behavioral tests plus a fresh APK build
are regression evidence, not a substitute for tablet acceptance after installing
a new APK. Building alone does not change the installed tablet app.

The same Android build entry point works without PowerShell on any supported
development host:

```sh
dotnet workload install android --skip-manifest-update
python3 scripts/build_android.py --android-sdk /absolute/path/android-sdk --java-sdk /absolute/path/jdk21
```

Use official host-specific Android SDK/JDK packages. `ANDROID_HOME` and
`JAVA_HOME` can replace the command-line paths. Dependency installation/license
acceptance is a separate explicit step described in the Android README. The
Windows PowerShell helper delegates to this same Python implementation. An
explicit `--install-serial` is required to install through ADB; by default it
only creates a development APK and hashes in ignored `dist`.

Start with the pinned SDK's manifests (`--skip-manifest-update`). The SDK pin
does not freeze a separately updated workload installation. BUILDINFO records
the SDK and workload information, and locked restore refuses a dependency drift.
Compare these records before changing workload versions or package locks.

Personal APK updates need the same signing key. A debug key generated on another
computer will not update an existing differently signed installation. Preserve
the development signing key outside Git, or test a new key on a separate
device/profile; uninstalling would remove private app data and is not an
automatic build step. Production signing is a separate release task.

## Official platform references

Checked for port planning on 2026-11-10; these are API/toolchain references,
not reused implementation code or hardware validation:

- [Install .NET on macOS](https://learn.microsoft.com/en-us/dotnet/core/install/macos)
- [Microsoft Apple-platform Xcode requirement](https://learn.microsoft.com/en-us/dotnet/ios/troubleshooting/xcode-requirement): match the chosen workload and Xcode release on the Mac; the SDK pin alone does not pin Xcode/workloads.
- [Apple IOHIDManager header](https://developer.apple.com/documentation/iokit/iohidmanager_h)
- [Apple IOHIDDeviceSetReport](https://developer.apple.com/documentation/iokit/1588656-iohiddevicesetreport)
- [Apple MIDISourceCreate](https://developer.apple.com/documentation/coremidi/midisourcecreate(_:_:_:))
- [Microsoft Android dependencies](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies)


## Other platforms and shared-resource work

See [the catalog workflow](../../src/Localization/README.md) before changing UI
copy. Common strings/help are shared; permissions, startup, connection recovery
and installation steps belong to their platform scope. Update translations and validate localized placeholders and hardware button names with the catalog checks.

Linux follows the Windows product milestone. A future host must choose native
USB permissions/udev rules, ALSA MIDI/appropriate routing and a scheduler before
UI/packaging; reuse Engine and catalog instead of porting WinUI. No Linux host
or udev rules have been implemented in this change.

iOS/iPadOS direct USB remains a later feasibility milestone. Reusable music code
and `ios` catalog scope do not establish USB entitlement, accessory access or
App Store eligibility. Validate documented device access and MIDI routing on
actual hardware before committing to a full host. No iOS host is included.

## Port acceptance checklist

| Area | Shared implementation | Host acceptance still needed |
| --- | --- | --- |
| Controller I/O | Report parsing, panel/OLED pixels and ordering | Enumeration, permissions, serial identity, report framing, cable reconnect |
| MIDI and timing | Notes, pressure, clock, Arp, Step and cleanup | Native ports, timestamp/wake precision, jitter and sustained playback |
| Lifecycle | Ownership barriers, hold suppression, generation cancellation | Sleep/wake, screen lock, background limits, device removal and shutdown |
| Persistence | Validated schema and MIDI-file generation | Atomic storage, permission denial/full disk, export/share, updates and rollback |
| UI/text | Shared catalog, fallback, contextual topics | Native navigation/accessibility, font scaling, text expansion, real RTL |
| Live desktop | One coordinator and Python script | Native MIDI/ownership adapters, script destination and tested Live version |
| Distribution | Source/notice inventory | Platform minimum OS/CPU, signing, package identity, store requirements |

Record OS/CPU, toolchain/workloads, app and Live versions with each hardware
result. Keep signing keys and per-machine paths outside Git. A successful
headless build is useful port evidence; it cannot certify native behavior.
