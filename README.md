# Deluxe Mikro Manager

Play MIDI instruments with a Maschine Mikro MK3 or use it as a control surface for Ableton Live 12. Deluxe Mikro Manager is the successor to Maschine Companion 0.6.0.

## Install on Windows

[Windows setup and Microsoft component terms](docs/user/WINDOWS-INSTALLATION.md#installing-the-github-version) · [GitHub Releases](https://github.com/ybelonozhkin/maschine-companion/releases)

The Windows installer includes Microsoft Windows App SDK for the settings window. Setup asks you to review and accept the [Microsoft component terms](LICENSES/windows-app-sdk-terms.txt). These terms apply to the bundled Microsoft components. The Manager source remains MIT-licensed.

## Start playing

Connect Mikro over USB. Open the manager, turn off **Controller standby** and choose **Deluxe Mikro Manager** as the MIDI input in your instrument. Press **Pad Mode** for drums or **Keyboard** for a scale layout. Your instrument supplies the sound.

- **Windows** — Windows 11 x64, 25H2 or later, with Windows MIDI Services and loopback support. [Quick start](GETTING-STARTED.md) · [Connection and settings](docs/user/WINDOWS-INSTALLATION.md)
- **Android (experimental)** — ARM64, Android 10 or later, USB host and MIDI support. [Build and connect](apps/Android/README.md)
- **Ableton Live 12 on Windows** — install the included Remote Script for transport, mixing, device control and clip editing. [Set up Live](integrations/ableton/README.md)

## Explore the controls

Use Note Repeat, Arp and experimental Chords, or create a pattern with Step and save it as MIDI. The standalone player works independently of Live and Native Instruments software.

[Playing guide](basic/README.md) · [Configuration](launcher/CONFIGURATION.md) · [Changes since 0.6.0](CHANGELOG.md)

## Build and contribute

See [CONTRIBUTING.md](CONTRIBUTING.md) for build commands, bug reports and pull requests. Shared tests run on Windows, macOS and Linux without a controller. The [architecture](docs/development/ARCHITECTURE.md) and [porting guide](docs/development/PLATFORM-PORTING.md) explain how the hosts share the musical engine.

## License and credits

Original project code and documentation are available under the [MIT license](LICENSE). The [app icon](packaging/windows/Artwork/README.md) has separate terms. See the [Windows notices](THIRD-PARTY-NOTICES.md), [Android notices](ANDROID-NOTICES.md) and [license files](LICENSES/) for components with their own terms.

An independent project by Accelerator Deluxe. Native Instruments, Maschine and Ableton Live are named to identify compatible products. [Privacy](PRIVACY.md)
