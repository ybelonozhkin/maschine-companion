# Changelog

All notable changes are documented here, using [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0] - 2026-12-29

### Added

- A Windows installer for GitHub downloads. Updates keep settings, device profiles and MIDI backups.

- Experimental Android support for playing MIDI instruments over USB, with shared sequencing and MIDI backups.
- Experimental Chords with scale-based harmonies, chord banks, inversions, Arp and Strum.
- Step editing by holding a pad, adjustable Keyboard Arp note length, pad colors and automatic MIDI backups.
- Windows settings with controller, MIDI and Live setup, local diagnostics and a language picker. Interface and quick help are available in 13 languages.
- Standalone playing on Windows without Native Instruments software.
- Live clip editing with Events, including note selection, navigation, copy and paste. Notes captures recent MIDI.

### Changed

- Maschine Companion is now Deluxe Mikro Manager. The MIDI ports and Live script use the new name.
- Hold Maschine to switch between standby and playing. Automatic Live integration can be switched on or off.
- In Keyboard, press the encoder to reset the octave or hold Shift and press it to return to middle C.
- Root notes use a brighter shade of the pad color. Lighting stays on when Live closes.

### Fixed

- Updated Android USB device detection for Android 13 and later.
- Improved pad feedback at fast repeat rates, Smart Strip response and recovery after reconnecting.
- Improved device navigation inside Drum Racks and selection of all clip notes in Events.

## [0.6.0] - 2026-11-03

### Fixed

- Browse no longer exits immediately because of a mouse click made before entering the mode.

## [0.5.0] - 2026-11-01

### Added

- Experimental Basic MIDI mode with local Pad/Keyboard layouts, scales, velocity controls, Pitch/Mod, Note Repeat and Arp, without a Live script.
- A local Step pattern with recording, duplication, Undo/Redo, quantization, a Smart Strip overview and MIDI-file export.
- Tray selection of Basic or Control surface, with Basic available while waiting for a Live script and deferred switching during playing.
- Per-serial MIDI channel, clock, display and layout settings, grouped with pattern actions under the controller's tray submenu.
- A global Detect command that shows the controller's serial until the next physical action, without consuming that action.
- Experimental MIDI aftertouch for played pads in Basic and Live, with per-device Off, Channel and Polyphonic modes.
- Internal tempo and external MIDI Clock input, with visible waiting status and note cleanup on clock loss.

### Changed

- Split the Live integration into smaller modules for state handling, display output, browser interaction and MIDI control registration.

## [0.4.0] - 2026-10-26

### Added

- Experimental controller handoff between the Live integration and Maschine VSTs, enabled with `EnableNativeHandoff`. Select between multiple Maschine instances manually in their Controller menus.
- Duplicate and Erase for the selected Session clip in Pattern; Shift + pad 9 (Clear) deletes selected notes in Events.
- Shift + encoder on Keyboard's Root Note page moves the pad range by octaves while preserving the root and scale.
- Plug-in: encoder press resets the selected parameter when Live provides a default; the Smart Strip adjusts it directly and displays its position, including a lit left LED at minimum.

### Changed

- In Plug-in mode, Shift + encoder changes parameters five times faster instead of providing fine adjustment.
- Reduced Step display overhead for dense MIDI clips.

### Fixed

- Temporary MIDI port creation and opening errors are retried automatically; Resume starts a new retry cycle if they persist.
- Fixed incomplete Live script cleanup after a disconnect error.
- Companion shutdown continues releasing resources after a cleanup error, including stopping the Note Repeat thread if note release fails.
- Reload Config reports when changed connection settings require a companion restart.
- Held notes are no longer cut short when recording starts after the count-in with Note Repeat and Arp off.

## [0.3.0] - 2026-10-24

### Added

- Optional Ableton Live integration through a Live Remote Script and a virtual MIDI port, using the Mikro MK3 in native mode.
- Pad Mode with 16-note banks, Drum Rack grid synchronization, track colors, empty-pad indication, selected-note lighting and note activity flashes.
- Keyboard mode with Live's root note and scale, highlighted roots and separate note ranges for Pad Mode and Keyboard.
- Step sequencer with 16 steps per page, sound selection while holding Select, loop duplication and a Smart Strip overview. The first step in an empty Session slot creates and launches a MIDI clip. Manually recorded notes are recognized at their nearest grid point without moving them.
- Pattern mode with a 4-by-4 Session clip grid, clip colors, playback states and a matching frame in Live. Select chooses a destination for recording or Step; Shift exposes four track Stop pads.
- Scene mode for launching four Session scenes from the right pad column. Pattern and Scene share their navigation position.
- Events mode for selecting notes by pitch or time range, with Erase and the editing commands printed on the pads: Undo, Redo, Quantize, Quantize 50%, Nudge, Semitone and Octave.
- Live transport controls, recording that follows Session or Arrangement focus, Restart, Loop, Tap Tempo, Metronome, Follow and held Grid adjustment. Track arming remains manual.
- Note Repeat with tempo synchronization, straight and triplet rates, swing, pressure-controlled velocity and Shift + Note Repeat to pin the mode.
- Keyboard arpeggiator with five note orders, octave range, gate, swing and Latch. Arp keeps each note's initial strike velocity.
- **Beta: Arp Rhythm** with 64 eight-step patterns and a pattern diagram on the display.
- **Beta: track navigation** with Group + arrows. Group + Shift + right creates and selects a MIDI track; holding Group displays the selected track's number and name.
- Browser navigation, folder and preset browsing, plug-in loading and the red Favorites Collection. Shift + encoder jumps directly by six items.
- Volume in 0.5 dB steps, 0.1 dB with Shift, and encoder press to reset to 0 dB. Tempo encoder controls, Fixed Vel, 16 Vel, and Smart Strip pitch bend and modulation.
- Plug-in parameter control: arrows select parameters, Shift + arrows select devices, and Shift + encoder gives fine adjustment. The display shows Live's formatted values.
- Arrangement navigation with Position and Markers pages. Position moves by one bar, or four with Shift; Shift + Scene switches Session and Arrangement views while preserving the controller mode.
- Two-line parameter display with a bold heading and a thin value line. Inverse fields identify the encoder target; long names retain their beginning and end.
- Indefinite Pause in the tray for handing the controller to another application. Resume also clears the pause caused by switching to MIDI mode after returning to native mode.
- Tray Vegas mode for a standby animation while its checkbox is enabled. Starting Live or Maschine clears the checkbox.
- Saved **Dim** checkbox in the tray for minimum OLED contrast.
- Build and installation scripts, tests and a controls guide for the Live integration.
- GitHub Actions builds for Windows x64, with downloadable binaries, file checksums and tag-triggered draft releases.

## [0.2.0] - 2026-10-12

### Added

- OLED press feedback: an underscore in the first row, cleared before launch or after an early release.
- Log entries for press-to-launch-command time, hold duration, and overhead.
- Windows lock/unlock notifications and input-desktop checks.

### Changed

- Pause actions and clear standby lighting when Windows is locked or the input desktop is unavailable.
- Recheck devices and applications after unlock before restoring standby lighting.

## [0.1.0] - 2026-10-11

### Added

- Initial release.
