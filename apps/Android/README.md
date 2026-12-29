# Android (experimental)

The native Android app uses the same C# Engine as Windows. It opens Mikro MK3
directly through Android USB Host and exposes an Android MIDI output named
**Deluxe Mikro Manager**. Play through an Android MIDI instrument, such as Koala
Sampler with a sounding sample kit.

The experimental APK
targets ARM64 tablets/phones with Android 10 or later and USB Host + MIDI support.
The app has been tested on a Samsung Galaxy Tab S9 FE with Android 16. Hardware coverage varies by feature.

The interface uses Material Components for Android through the .NET bindings,
with system light/dark and dynamic colors. Controller contains connection and
playing actions; Recordings contains MIDI backup sharing; Settings groups
controller and MIDI preferences. Help, About and Language are available in the
top menu. Compact windows use bottom navigation; wider windows use a navigation
rail and a bounded content column. The launcher provides adaptive and monochrome
icon layers; the ongoing connection notification uses a controller icon.

## Play

1. Connect Mikro by a USB data cable/OTG adapter to the tablet. Use a powered
   USB hub if the tablet cannot supply enough power.
2. Open Deluxe Mikro Manager, allow notifications, tap **Connect Mikro** and
   allow its USB permission dialog. Open your MIDI instrument and select
   **Deluxe Mikro Manager** as MIDI input if it does not connect automatically.
3. Use **Pads**, **Keyboard**, **Chords**, **Arp** or **Step**, on the controller or in the
   app. The encoder and hardware controls follow the shared
   [Basic controls](../../basic/README.md). Arp requires at least one held note;
   with one note it sounds like a repeat, with several notes it cycles pitches.
4. In Step, pads toggle steps of the selected pitch. Adding the first step to an
   empty pattern starts playback, as in Windows standalone playing. Play/Stop/Rec
   operate the local pattern. MIDI channel and internal BPM can also be set in
   the app. USB reconnection retains the selected mode; press Pad Mode or tap
   Pads to return to freestyle playing.

Hardware banks/encoder, Keyboard arrows/scale, Fixed/16 Vel, Note Repeat/Arp,
Pitch/Mod strip, Step pages/Select, Duplicate/Erase, Grid and Undo/Redo use the
shared Engine. The normal OLED uses the same licensed
Helvetica bitmap fonts, positions, inversion and rhythm graphics on both hosts.
See the Basic controls guide for the button combinations.

**Settings** adds internal/external clock selection, Off/Channel/Polyphonic
aftertouch, Fixed Velocity value (1–127) and OLED Dim. Settings persist locally.
External MIDI Clock enters through the app's **MIDI Clock** input port; route
the clock output of your Android host to it. Ordinary notes still play while
external clock is unavailable; Arp and Step wait, as on Windows.

**Play / Stop / Rec control Deluxe Mikro Manager's local Step pattern.**
Use Koala’s own transport to control its sequencer. Keyboard sends a
scale of MIDI notes; with Koala's usual drum mapping, notes outside its mapped
sample range can be silent. A melodic instrument interprets those as pitches.

The foreground notification keeps the USB/MIDI service available when the
instrument is in front. **Pause** releases notes; **Disconnect** releases USB
and stops that foreground session. After unplug/replug Android may ask for USB
permission again. If the OS has stopped the app, open it and tap Connect again.
Keep Manager as the USB owner and select its MIDI output in your instrument.

**About > Diagnostics > Check MIDI** runs a short generated-note and MIDI-clock
check through the shared Engine and Android MIDI. It can run before Mikro is
connected. Physical USB input, controller feedback and instrument sound are
separate checks.

## Automatic MIDI backup

Nonempty local Step patterns save automatically, without a picker, in:

`Downloads/Deluxe Mikro Manager/MIDI Autosave/`

The app keeps an atomic private copy, then mirrors it to its own Downloads file.
Allow a few seconds after an edit. **Share latest MIDI** shares that file with
Android's normal chooser. Other apps' files are not scanned or modified and no
broad storage permission is requested.

These MIDI files are musical backups, not editable app sessions: there is no
pattern import yet. Freestyle playing is not continuously recorded unless Rec
records it into Step. Closing the app loses the in-memory pattern while leaving
its nonempty MIDI backup; empty patterns do not overwrite previous music.

## Build from source

Use the SDK in `global.json`, the `android` .NET workload, Android SDK platform
36/build-tools and JDK 21 from official distributions. For example, after
installing the workload, the project's `InstallAndroidDependencies` MSBuild
target can install the official SDK/JDK dependencies with the documented paths.
See [Microsoft's installation guide](https://learn.microsoft.com/en-us/dotnet/android/getting-started/installation/dependencies).

Python 3.9+ is used by the build helper. On macOS/Linux use the same build without
PowerShell, with official SDK/JDK distributions for that development host:

```sh
python3 scripts/build_android.py --android-sdk /absolute/path/android-sdk --java-sdk /absolute/path/jdk21
```

`ANDROID_HOME` and `JAVA_HOME` can supply those paths. Building does not install
on the tablet. See [platform porting](../../docs/development/PLATFORM-PORTING.md)
for shared-code boundaries and signing-key continuity across computers.

```powershell
dotnet workload install android --skip-manifest-update
.\scripts\Build-Android.ps1 -AndroidSdkDirectory C:\path\android-sdk -JavaSdkDirectory C:\path\jdk21
```

The helper uses locked restore, Release configuration and embedded runtime. It
creates a development APK, SHA-256 list and source/build info in ignored
`dist/`. Optional `-InstallSerial` installs only to that explicit ADB target.
Building does not publish anything. The Windows solution excludes this workload;
build the Android project separately.

Personal builds currently use the developer's local Android debug signing key,
even in Release configuration. Preserve the key outside Git for upgrade
continuity; production signing/store packaging is a separate step. No keys,
SDK downloads, APKs, device captures or private test evidence belong in Git.
The app carries inherited and .NET Android license notices in its assets.

## Shared development resources

The app references the production Engine and Localization projects. Music and
sequencer changes belong in Engine; interface copy belongs in the shared
[strings catalog](../../src/Localization/README.md). Android 13+ system app-language settings and Manager's Language picker share AndroidX application locales. Android 10–12 use AndroidX persistence and the in-app picker. Existing language choices migrate on first launch. The system language list is generated from `src/Localization/languages.json` by `scripts/localize.py`.
Native Help includes setup, playing and clock topics.
Musical preferences use the shared versioned codec with legacy preference
fallback; package identity and signing remain unchanged. Build-only verification
does not install the new APK or replace a user's existing data.

## Preparing a GitHub and Google Play release

Use a fresh checkout and Android Build Tools 36.0.0. Run the following in a terminal, replacing 2 with the next unused version code. Increase it for each new release across both channels.

    python scripts/build_android.py --bundle-code 2

The output in dist/android-inputs-* is for signing only. It includes a test APK, an unsigned Play bundle and a record of the source revision, version and hashes. Keep private keys and passwords outside the checkout and build logs.

- GitHub APK: sign the APK with the app signing key using apksigner. Verify the APK and compare its only signing certificate to the saved app certificate.
- Google Play: sign the AAB with a separate upload key using jarsigner. When enrolling in Play App Signing, choose your existing app signing key and follow the Play Console encrypted export instructions. Check the app signing certificate fingerprint before releasing.
- Use the same application ID, com.acceleratordeluxe.mikromanager, and the same app signing certificate for both channels. Test an update in each direction with increasing version codes and verify that settings survive.
- Personal test builds have a different certificate. Save MIDI backups before replacing one with a release build. Removing the old app clears its private data.

See [Android app signing](https://developer.android.com/studio/publish/app-signing).
