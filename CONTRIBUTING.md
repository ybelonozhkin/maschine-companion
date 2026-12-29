# Contributing to Deluxe Mikro Manager

Bug reports, fixes, translations and hardware test results are welcome. A clear way to reproduce a problem is often the most useful contribution.

## Report a bug

Include the Manager version, operating system, controller and host app version if relevant. Describe the starting mode, the buttons you pressed, what you expected and what happened. For example, “In Keyboard, I held Shift and pressed the encoder. The display changed to C, but the next pad still played D.”

Share only the relevant log lines. Remove personal paths, device serial numbers and details of your music projects. Report security issues privately to acceleratordeluxe@gmail.com.

## Send a change

1. For a new feature or a change to the pad layout, open an issue first. Small fixes can go straight to a pull request.
2. Start a branch from `main`. Keep each pull request focused on one change.
3. Add a regression test when practical. For changes musicians will notice, add a short entry under `[Unreleased]` in [CHANGELOG.md](CHANGELOG.md).
4. Describe how you tested the change. List any hardware or host checks that still need a volunteer.

## Find the right place

- [Engine](src/Engine/) handles playing, timing and sequencing across platforms.
- [Live](src/Live/) and the [Remote Script](integrations/ableton/) connect the controller to Live.
- [Windows](apps/Windows/), [Settings](apps/Windows.Settings/) and [Android](apps/Android/) handle platform-specific behavior.
- For translations, follow the [localization guide](src/Localization/README.md). Keep printed button names and MIDI port names as they appear on the device and in the host.

See the [architecture guide](docs/development/ARCHITECTURE.md) for how the pieces fit together.

## Run checks

For shared code on Windows, macOS or Linux, install Python 3.9+ and the .NET SDK selected by [global.json](global.json). Run from the repository root with `python3` or `python` on Windows.

```sh
python3 scripts/check_portable.py
```

This checks shared code, translations and Live integration without a controller. For just the Python Remote Script tests, run the following command.

```sh
python3 -m unittest discover -s tests -p "test_ableton_*.py"
```

For the Windows build, add Visual Studio C++ Build Tools, the .NET Framework 4.8 targeting pack and Windows SDK 10.0.26100.0. Run the following in PowerShell.

```powershell
.\scripts\Build.ps1 -Package
```

For the GitHub installer, use Inno Setup 7 and run `.\scripts\Build.ps1 -Installer`. See [Windows packaging](docs/development/WINDOWS-PACKAGING.md).

For Android, follow the [Android build guide](apps/Android/README.md).

## Licensing

You keep the copyright to your work. By submitting a pull request, you agree to license your original contributions under the project's [MIT license](LICENSE).

For third-party code or assets, include the source, license and required notices. For controller behavior, describe the documentation or test that informed the change. Use small synthetic examples for test data.
