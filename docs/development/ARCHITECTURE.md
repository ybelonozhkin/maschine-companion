# Architecture and compatibility

The Windows solution contains four portable libraries, the Windows manager,
a WinUI settings application and their Windows-only settings contract.
Android references Engine from a separate workload-specific project:

- `src/Engine`: .NET Standard 2.0, with music (Arp/Note Repeat, clock, Step,
  layouts, expression), Mikro input decoding, portable settings, power-hold logic,
  controller ownership policy and ordered/deduplicated panel output.
- `src/Live`: .NET Standard 2.0, with the complete desktop controller coordinator,
  script feedback models, discovery/lease, acquisition retry and MIDI commands.
  It references Engine; Engine does not reference Live.
- `apps/Windows`: .NET Framework 4.8, with tray UI, device/MIDI/NI adapters,
  Windows timer precision and worker lifetime, Live platform adapters and GDI OLED rendering.
- `apps/Windows.Settings`: .NET 10 / WinUI 3 settings and native help. It runs
  only while the window is open; MIDI, USB and music remain in the manager.
- `src/WindowsShell`: .NET Standard 2.0, typed Windows settings messages and
  bounded length-prefixed JSON. This is not a music or cross-platform UI library.
- `apps/Android`: .NET 10 for Android, with native UI, public USB Host/MIDI
  services, background music/feedback workers, shared OLED with Canvas fallback
  and MediaStore backups.

Windows references the independently built Engine and Live DLLs. Engine, Live and Localization have no
Windows SDK, WinForms, GDI or P/Invoke references. Future platform hosts use
these projects rather than copied implementations. .NET Standard 2.0 is a temporary
compatibility bridge to the current Framework host, not a requirement to retain
the old Windows runtime forever.

Windows MSIX keeps read-only application assets separate from per-user settings,
profiles and logs. Package identity, data-folder access and optional StartupTask
are Windows host concerns; the musical Engine remains unchanged. See
[Windows packaging](WINDOWS-PACKAGING.md) for portable migration and acceptance.

`NoteRepeat.Pump` and its state are portable; `WindowsNoteRepeat` owns the worker,
wake event and WinMM timer-resolution lease. Other hosts must supply their own
scheduler. Musical events must not be discarded like obsolete LED frames.
`BasicSequencer` and `BasicClock` receive time/output callbacks; physical I/O is
outside the Engine. Its MIDI-file export does not yet save a resumable session.

`BasicController` is in Engine. It owns layouts, note lifecycle, repeat/Arp,
Step and device feedback state without a Windows worker or renderer. Windows
uses `WindowsBasicController` for scheduling and timer precision; Android
serializes core access on its own music worker and renders output separately.
Text/pitch helpers are portable; system-font fallbacks and physical transport
stay in each host.

Normal Mikro OLED rasterization and its licensed Helvetica data now also live
in Engine, producing the same 128x32 pixels and HID reports for both hosts.
Windows retains its system-font fallback for unsupported Unicode/large serial
labels; Android retains a Canvas fallback. Pixel comparisons against the former
Windows renderer cover normal Basic screens, clipping, inversion/cells and Arp
rhythms. The font generator writes Engine's checked-in data.

`MikroUsbReport` normalizes complete short USB controls/pad reports into the
fixed slots consumed by `MikroInput`; Windows HID already supplies those slots.
Tests drive short packets all the way through BasicController and its transport,
bank and keyboard state. Android hardware validation is still separate from
these synthetic checks. `MidiClockBytes` assembles split Song Position messages
for byte-stream hosts; the clock itself stays shared.

The first move preserves global C# type names. Public Engine types are the small
cross-assembly API; application internals remain private to the Windows assembly
except for its test friend assembly. The complete `AbletonIntegration` partial
group is owned by `src/Live/Controller`; never split its parts across assemblies.

Other components:

- `src/Localization`: independent .NET Standard 2.0 library for the shared CSV
  text catalog, named templates, platform scopes, language fallback and embedded
  help. Windows Settings and Android reference the same assembly; native future
  hosts can also consume generated platform JSON. The shared catalog covers 13 languages for the interface and quick help.
  See [language policy](../../src/Localization/README.md).
- `integrations/ableton`: the existing Python Remote Script and controls guide.
- `native/windows-midi`: C++ bridge and application manifest.
- `assets/fonts`: licensed source BDFs, checked-in generated tables in Engine.
- `tests/Engine`: a modern .NET console host runs HID, expression, Arp/repeat,
  power-hold, output ordering and controller-ownership checks against the actual
  portable DLL, plus a clock/Step lifetime.
- `tests/Live`: portable feedback/discovery tests and MIDI wire examples against
  the actual Live DLL. A headless host also exercises the full coordinator with
  controlled time, loopback packets and platform-shaped probes. The same
  discovery test source also runs on Windows.
- `tests/Windows`: existing application, rendering, ownership and lifecycle tests;
  real MIDI Services loopback is requested separately.

## Windows controller state and Live connection

The user-facing states are Controller standby and On. Pause manager is a
transient ownership override; it preserves standby and automatic connection
preferences. `ControllerStandby` is saved independently of
`AutomaticallyConnectLive`, which defaults to false. The old `EnableAbleton`
setting is accepted when the new standby key is absent. Per-device Profile is
retained for file/API compatibility and is not a user-facing mode selector.

`LiveScriptLink` discovers the installed script over IPv4 loopback. `MH1`
contains an opaque script session, feedback epoch and NI ownership metadata.
The manager replies with a session-matched `MA1` passive/active lease. Replies
are rate-limited, role changes are immediate, and either side expires a silent
peer after two seconds. A healthy peer is pinned to avoid competing script rows.
Current-script readiness does not depend on an executable name. Process
observation remains auxiliary for native ownership cleanup and app-launch guards.

Without an active lease the script publishes ownership metadata only; all MIDI
control callbacks are gated and active listeners/held edit state are cleaned up
on deactivation. This keeps Maschine observation available with automatic Live
connection off. Missing manager/controller/MIDI endpoints are normal states.
Without a script the Windows host keeps its standalone instrument functions
and still requires NI permission when NI coordination is present. Track-based
Maschine selection is known through the script, not through process discovery.

Automatic connection waits while the local controller has held input, Arp
notes, playback or recording. Disconnect and ownership loss still release MIDI
voices immediately and suppress held-pad replay. The shared music Engine stays
independent of discovery, WinForms and NI adapters.

The executable, mutex, exit event and startup registration retain their original identifiers. MIDI ports and the Live integration use the new product name.
The user-visible Windows name is Deluxe Mikro Manager. Per-serial settings and
the existing INI format remain compatible with the new optional keys. The developer output stays in `bin/` so the
existing executable's parent-directory lookup continues to work.

The build scripts run locally. Publication is a separate step. Runtime settings,
SDK downloads, captures, VM images and legal/research assessments are not source
or release inputs. Packaging copies an explicit allowlist, including Engine,
application config and inherited/third-party notices, and verifies all hashes.

The WinUI shell uses native NavigationView, SettingsCard/SettingsExpander,
ToggleSwitch and RadioButtons. Language stays visible in the navigation pane;
the fixed English label remains discoverable in any selected language.
Controller is the landing page with connection, standby, display and hardware
button preferences. MIDI and Ableton Live have separate pages. Start up, Data, Help and About are separate navigation items. Pause manager
stays beside Language in the navigation pane. Page construction
lives in SettingsPages.cs; the window owns navigation, IPC and snapshot binding.
Closing the window ends only the UI
process. Reopening Settings reuses an existing window or launches a new one.
The manager publishes snapshots and validates a fixed command set through a
per-user, per-install local named pipe. The ACL allows the current user and
denies network access; frames and request values are bounded. No arbitrary
process launch or expression evaluation is exposed by the protocol. User-picked
standby applications and the existing script installer remain explicit actions.
The shell cannot access music objects directly. The Windows App SDK and .NET
runtime are bundled self-contained at the package root, with a hashed runtime
inventory; the manager remains in bin. Android references neither this shell
nor WindowsShell. Other platforms retain native settings and lifecycle adapters.

`AutomaticControllerOwnership` requires explicit environment, serial and NI
factory callbacks. Windows composes those in its host; there is no implicit
Windows service or direct-access fallback inside the shared policy. Unknown
environment/identity remains blocked. The host must invalidate voices and old
output generations before calling `CompleteTransition`. The existing optional
`INiOwnership`, `INiDeviceIdentity` and `INiOwnershipRecovery` contracts also live
in Engine; moving them does not add an NI transport to other platforms.

`PanelOutput` accepts a renderer callback. Windows supplies its existing
`BankScreen` renderer including Unicode fallback. Other hosts can supply their
fallback around `MikroOledRasterizer`, retaining the same latest-frame policy.
This is a serialized output worker component; it is not an input/music queue.

`LiveMidiCommands` encodes control changes through one host-supplied delivery
method. `LiveMidiOutput` adds endpoint/note lifetime. Windows `NativeMidi`
inherits it while retaining endpoint creation,
WinMM delivery, note/expression lifetime, locking and cleanup. The Android
instrument host still needs only Engine and its Android MIDI service.

`python3 scripts/check_portable.py` builds/tests both shared libraries and the
Python script without Windows/Android workloads. Source-boundary checks reject
platform API imports or host project references in the shared modules. The root
solution remains a Windows build entry point, not a universal host application.
See [platform porting](PLATFORM-PORTING.md) for the Mac onboarding sequence and
the explicit platform adapter contract.


`LivePlatform` is the required host factory for the coordinator. Windows uses
`WindowsLiveController.Create` to compose it, keeping native adapters inside
`apps/Windows`. `ILiveTime` supplies elapsed/monotonic timestamps; the default is
portable Stopwatch time. The whole state machine, input dispatch, Basic/Live/
Standby handovers, rendering decisions and latest-frame worker are shared.
The coordinator binds its own loopback feedback socket and exposes FeedbackPort
for dynamic-port hosts/tests; no Windows process or UI API is called by it.

Host factories provide MIDI output, clock/activity inputs, scheduling for shared
NoteRepeat and BasicController, a serialized flash timer, NI ownership, native
app observation, report writing and an OLED fallback. Browser automation is an
optional capability with a disabled default. Screen text and validated logical
browser commands are shared; platform UI/accessibility actions stay in adapters.

The coordinator owns returned adapters and supplied ownership, including cleanup
on a failed startup. Its normal Dispose attempts every cleanup and aggregates
errors. Clock input Stop releases an endpoint while preserving the adapter for
future Tick; Dispose ends its lifetime. The host must schedule Tick/Feed/settings
and timer callbacks on one serialized context and join its music workers during
Dispose. Input/music events must retain their order even when LED frames coalesce.

The experimental Android app shares the Engine with Windows.
Device requirements and test coverage are in `apps/Android/README.md`.
macOS has not been implemented. Full port acceptance requires real hosts,
lifecycle tests and timing measurements on the corresponding systems.


## Cross-platform development contract

Use `DeluxeMikroManager.Portable.slnx` and `python3 scripts/check_portable.py`
for SDK-only work on Windows, macOS or Linux. This solution builds production
Engine, Live and Localization plus their headless tests without any desktop
SDK/workload. The root Windows solution and Android workload project are host
builds. Portable checks enforce source dependency boundaries and run Python
Live-script/catalog tests; they do not simulate native hardware acceptance.

`DeviceSettingsCodec` owns the musical field mapping used by Windows INI storage
and Android preferences. Its versioned invariant document is suitable for future
hosts; language, startup, platform clock-port names, paths and signing credentials
remain host concerns. Android reads its legacy keys and retains them when saving
alongside the versioned value for update/rollback compatibility. This is a
settings schema, not a resumable sequencer-session format or cloud sync.

Add music behavior once in Engine and portable regression fixtures. Hosts adapt
transport, timing, storage and UI. A shared feature needs host acceptance on each
platform that advertises it; sharing source does not imply identical capability.
Windows-only integration code, shell IPC and startup flags never become implicit
requirements for the Android or Mac app. Keep one mainline and separate
native apps; platform branches or duplicated sequencers would reintroduce drift.

`src/Diagnostics` owns shared compiled build identity, bounded diagnostic files and
masked support-report generation. Engine and Live do not reference it. Platform
hosts choose directories and fatal-event wiring. See
[versioning and diagnostics](VERSIONING-AND-DIAGNOSTICS.md).
