# Playing instruments

Turn off **Controller standby** to play. With the default **Start playing** hold action, you can also hold **Maschine**. Enable **Deluxe Mikro Manager** as a MIDI input in your instrument. In a DAW, arm the instrument track or enable monitoring.

In Live, enable **Track** for this input and select an instrument track. In Deluxe Mikro Manager, clear **Automatically connect to Ableton Live** on the **Ableton Live** page to use standalone instrument controls.

**MIDI > MIDI channel** selects channels 1-16. Pad Mode starts at note 36, matching Live's default Drum Rack bank. Keyboard has its own root, scale and range. Your music application supplies the sound, monitoring and recording.

Screen and standby options are on **Controller**. MIDI channel, aftertouch and Keyboard Arp note length are on **MIDI**. Pattern actions are in the tray’s **Step sequencer** menu. Preferences are associated with each controller. Open **Data > MIDI pattern backups > Open folder** for pattern backups.

**Identify controller** shows the serial on the OLED, including in standby. Your next controller action restores the usual screen.

## Controller access

Deluxe Mikro Manager coordinates controller access with NI software. When control changes, release the pads before playing again.

The installed Live script provides track-based handoff with Maschine plug-ins. Select a Maschine track to use NI controls, then select another track to return to your instrument controls. See **Using Ableton Live > Using Maschine with Live**.

Use **Pause manager** to free the controller for another app, then clear the same checkbox to return.

## Controls

| Control | Action |
| --- | --- |
| Pad Mode | Play a 16-note bank; turn the encoder to change banks; press it to reset the range. |
| Keyboard | Play a compact scale layout. Arrows choose Root Note, Scale or Scale Mode; turn the encoder to adjust. Shift + encoder on Root Note changes octaves. Encoder press resets the starting octave. Shift + encoder press resets the root and starting note to middle C (MIDI 60). |
| Chords | Play a chord from each pad. Arrows choose a chord parameter; turn the encoder to adjust. Keyboard and Chords share Root Note and Scale. |
| Fixed Vel / Shift + Fixed Vel | Fixed velocity / 16 velocity levels for the last played note. |
| Pitch / Mod | Assign the Smart Strip to pitch bend or modulation. |
| Note Repeat in Pad Mode | Hold for repeats; Shift + Note Repeat pins it. Encoder changes Rate or Swing, selected with arrows. Pressure changes repeat velocity. |
| Note Repeat in Keyboard / Chords | Toggle Arp; arrows select a parameter and encoder changes it. Shift + Note Repeat toggles Latch. Arp retains the strike velocity. |
| Tempo | Show clock source and BPM; encoder changes internal tempo in whole BPM. Tap sets internal tempo. |
| Step | Toggle local Step editing; encoder changes pages. Hold Select to audition/select a sound, change its bank/root with the encoder, or reset with encoder press. |
| Play / Stop / Restart / Rec | Play, stop, restart or toggle recording into the local pattern. Ordinary pad playing works while stopped. |
| Duplicate in Step | Double the pattern, up to 64 bars of 4/4. |
| Erase in Step | Remove notes of the selected pitch. |
| Shift + Grid | Hold and turn the encoder to choose the local grid. |
| Shift + pads 1 / 2 | Undo / Redo local pattern edits. |
| Shift + pads 5 / 6 | Quantize / Quantize 50% for the local pattern. |
| Shift + pad 9 | Clear notes of the selected pitch. |

There are 13 local scales: Major, Minor, Dorian, Phrygian, Lydian, Mixolydian, Locrian, Harmonic Minor, Melodic Minor, Major and Minor Pentatonic, Blues and Chromatic. The controller saves your scale selection. Lighting shows the note layout and playing activity.

## Chords

Press **Chords**, use the arrows to select a parameter, then turn the encoder. **Bank** selects Harmonizer, Triads, Sevenths, Suspended/Add9 or Open voicings. Harmonizer adds a **Type** page for choosing a particular chord shape. The other pages are Root Note, Scale, Scale Mode, Inversion and Voicing. Hold Shift while changing Root Note to move by octaves. Use a polyphonic instrument or a chromatically mapped sample to hear the whole chord.

With Scale Mode on, Harmonizer builds chords from scale degrees; with Chromatic selected, it uses fixed intervals. The ready-to-play banks follow the same root layout. Inversion changes the bass note; Open voicing spreads the notes across octaves. The controller saves these choices. New pad strikes use the current settings; held chords keep their original notes until release.

In Chords, **Note Repeat** opens Arp settings. **Played** plays each held chord in pad-press order; **Chord** repeats all held chords together. **Shift + Note Repeat** toggles Latch. Press Chords to return to chord settings while Arp continues. Press Note Repeat while its settings are open to turn Arp off.

Choose **Strum** as the Arp Type for one short roll per pad strike. Set the first-to-last-note time on the Strum page and choose Up, Down or Alternate on the Direction page. Choose **Chord** for rolled repeats on the rhythmic grid. At fast rates, the roll shortens to fit the current gate. Releasing a pad cancels its remaining rolled notes.

Rec and MIDI backups capture the notes and timing produced by Chords, Arp and Strum. Step edits the recorded pitches individually. Chords is experimental.

## Aftertouch

Choose **MIDI > Aftertouch > Channel pressure** or **Polyphonic pressure** to send held-pad pressure to your instrument. Off is the default. Channel pressure applies the strongest held pad's pressure to the whole MIDI channel; Polyphonic pressure sends pressure separately for each note. The instrument or preset needs a pressure assignment, such as filter cutoff or vibrato.

This experimental feature works for Pad/Keyboard playing and Step Select audition, including Fixed Vel and 16 Vel. Note Repeat uses pressure to change repeat velocity; Arp keeps each note's strike velocity. To capture pressure expression, record into an instrument track in your music app.

## Local pattern

Step edits one looping pattern. The first step in an empty pattern starts playback when clock is available. Rec records pad notes, including their velocity and held duration. Notes played slightly off-grid appear at their nearest step and keep their original timing.

The Smart Strip shows the whole pattern, with the page being edited in white and a bright playback marker.

Local patterns that you record or edit are saved automatically in **Documents/Deluxe Mikro Manager/MIDI Autosave**. Open **Data > MIDI pattern backups > Open folder** to find them. Changes are backed up about once a second and again on normal exit. Each app session and sequencer reset uses a new timestamped file.

Use the tray’s **Step sequencer > Save MIDI file…** to export a copy wherever you choose. Each MIDI file contains one full cycle of the pattern's notes, velocities and durations, plus tempo and a 4/4 time signature. Open it in your music app and choose an instrument to continue working. **Reset step sequencer…** starts a fresh pattern and retains your controller settings.

## Clock

The tray’s **MIDI > Internal** clock source is the default. Tempo and Tap control the app's clock; Note Repeat and Arp work even while Step is stopped.

For synchronization from Live:

1. Choose **MIDI > External MIDI**.
2. Leave **MIDI > External input** set to **Deluxe Mikro Manager Send**.
3. In Live's MIDI output settings, enable **Sync** for **Deluxe Mikro Manager**. This is the return direction of the same virtual cable.
4. Start Live's transport. External MIDI Start/Continue/Stop control local Step playback.

You can select another MIDI clock input in the tray. The Tempo screen shows **External** and received BPM, or **Waiting** while it waits for clock. Pad playing stays available throughout; repeats and sequencing follow the selected clock source.

## Live connection and standby

Turn on **Automatically connect to Ableton Live** on the **Ableton Live** page to use the installed control-surface script. Standalone playing stays available while the script connects. Manager waits while you hold notes, run Arp, play a local pattern or record locally. Finish the current activity to allow the switch. Turn off automatic connection to keep standalone controls while using Live as your instrument host.

Turn on **Controller standby** to keep Mikro idle with a dim Maschine button. Turn it off to play. Holding Maschine from standby uses the action selected in **Controller > Maschine button > Hold in standby**: **Start playing** or **Open selected app**. While Manager controls Mikro, holding Maschine returns it to standby. The MIDI port stays available during standby.

## Held-step editing

In the local Step sequencer, tap a pad to add or remove a step. Hold it to view its parameters. Use the arrows to select Velocity, Length or Chance, then turn the encoder. Shift makes larger changes. Several held steps change together. A complete editing gesture is one Undo action. Length is a percentage of the current grid step. Chance is evaluated each time the local pattern reaches a note. MIDI backups contain the pattern's notes, velocities and lengths.

## Instrument preferences

Choose Instrument pad color in Controller settings. Keyboard and Chords retain contrasting root notes. In MIDI settings, Fixed Keyboard Arp note length holds generated notes for the chosen 1-2000 ms duration. Different pitches can overlap. The Arp Length page adjusts this duration in 10 ms steps. Turn off Fixed Keyboard Arp note length to restore tempo-relative note lengths. Set the release envelope in your instrument to shape the sound after note-off.

On Windows, Block controller when Windows is locked controls whether locking the session pauses controller access. It starts switched off, allowing controller activation and playing while Windows is locked.
