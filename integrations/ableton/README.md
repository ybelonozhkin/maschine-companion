# Using Ableton Live

In Deluxe Mikro Manager, open **Ableton Live**. Check the **Ableton User Library** location, using **Choose User Library…** if needed. Close Live and select **Install or update script**. Reopen Live. In Live's Control Surface settings, select **Deluxe Mikro Manager**, with **Deluxe Mikro Manager** as Input and **None** as Output. Enable **Track** for this MIDI input. In Deluxe Mikro Manager, select **Automatically connect to Ableton Live** to connect the controls when the script is ready.

Standalone instrument playing stays available while Live is closed or its integration is disconnected. Manager waits while you hold notes, run Arp, play a local pattern or record locally. Finish the current activity to allow automatic connection. **Controller standby** and **Pause manager** retain their settings when Live starts.

## Using Maschine with Live

With the script enabled, selecting a track containing Maschine gives the controller to NI. Selecting another track lets the manager request it again. Detection includes Maschine inside Rack chains. With multiple Maschine instances, choose Mikro in the intended instance's **Controller** menu.

The script keeps observing Maschine when **Automatically connect to Ableton Live** is cleared. This provides track-based handoff while using standalone instrument controls in Live.

For ordinary MIDI playing, route **Deluxe Mikro Manager** to an instrument track. The installed Live script adds track-based handoff with Maschine plug-ins. Use **Pause manager** to free controller access for another app, then clear it to return.

**Events** opens Clip View from any controller mode. With a MIDI clip selected, it enters note selection and editing; press Events again to return to playing. Select an existing clip in Session or Arrangement to choose what to edit.

## Display and lighting

The OLED shows the current parameter and value. An inverse value is the encoder target; lit arrows indicate another parameter page. Hold **Group** to see the selected track's number and name.

Use **Controller > Dim controller screen** in Deluxe Mikro Manager to adjust OLED brightness.

For expressive held notes, choose **MIDI > Aftertouch > Channel pressure** or **Polyphonic pressure** in Deluxe Mikro Manager. Use an instrument preset with the matching pressure message mapped to a sound parameter, and record into its instrument track in Live. See **Playing instruments > Aftertouch** for details.

Available buttons are dim and active functions are bright. Drum Rack pads show occupied cells in the track color. The selected sound stays brighter; played notes flash. Other instruments light all 16 pads.

## Playing and transport

Pads send velocity-sensitive MIDI notes to the track receiving **Deluxe Mikro Manager** input.

**Chords** plays harmonized chords using Live's Root Note and Scale. Use the arrows and encoder for Bank, Type, Root Note, Scale, Scale Mode, Inversion and Voicing. **Note Repeat** adds Arp, Latch and Strum using the same controls as standalone playing. Install the current control-surface script from the manager's **Ableton Live** page to share the complete scale. Live records the generated notes and timing into the receiving track. See **Help > Playing instruments > Chords** for the playing controls.

| Control | Action |
| --- | --- |
| Notes | Capture recently played MIDI into a clip, following Live's current Session or Arrangement view. |
| Play / Stop | Start / stop Live's transport. |
| Rec | Toggle Session Record or Arrangement Record, following the focused view. |
| Tap | Tap tempo. |
| Shift + Tap | Toggle the metronome. |
| Restart | Start playback from Arrangement position 1.1.1. |
| Shift + Restart | Toggle Arrangement Loop. |
| Follow | Toggle playback follow/scroll. |
| Shift + Scene | Switch between Session and Arrangement views. |

In Session, select a scene or clip before recording; the recording clip opens in the editor. In Arrangement, arm the track, place the playhead and press Rec and Play.


## Arrangement navigation

Press **Shift + Variation (Navigate)** to enter navigation. Press **Variation**, with or without Shift, to leave it. The arrows select two pages:

| Page | Encoder | Shift + encoder |
| --- | --- | --- |
| Position | Move one bar | Move four bars |
| Markers | Previous / next Arrangement locator | Same |

The screen shows the position or locator name. Moving while stopped sets the next Play position; moving during playback keeps transport running. Pads retain their current function.

Navigation works in both Session and Arrangement views and remembers the last page. **Shift + Scene** switches the visible view while keeping the current controller mode. The arrows stop at the first and last navigation page.

## Pad Mode and Keyboard

**Pad Mode** provides banks of 16 notes. Turn the encoder to change banks; press it to return to notes 36-51 (C1-D#2). With a Drum Rack, the controller and Live's visible pad grid follow each other.

**Keyboard** lays out ascending notes from the bottom-left pad. With Scale Mode on, pads use only the selected scale; with it off, they are chromatic. Root notes are highlighted.

Use the arrows to choose a parameter, then turn the encoder:

| Page | Encoder action |
| --- | --- |
| Root Note | Change the starting note by semitones and update Live's root. Hold Shift to move by octaves, keeping the same root and scale. |
| Scale | Choose Live's scale. |
| Scale Mode | Turn right for On, left for Off. |

Press the encoder to reset the starting octave for the current root. Shift + encoder press resets the root and starting note to middle C (MIDI 60, C3 in Live). Each track remembers separate Pad Mode and Keyboard ranges. The layout uses Live's standard 12-tone scales.

## Track selection (beta)

Hold **Group** and use the arrows to select tracks, including Returns and Main.

**Group + Shift + right arrow** creates and selects a MIDI track after the current track, or at the end when a Return or Main is selected.

## Events: note selection and properties

### Copy notes to a new position

1. Select a MIDI clip and press **Events**.
2. Select notes on **NOTE SELECT**, then press **Shift + pad 11 (Copy)**.
3. Press **Shift + Variation** to open **CLIP POSITION**.
4. Turn the encoder to choose the insertion position shown on Mikro.
5. Press **Shift + pad 12 (Paste)**, then **Variation** to return to Events.

Choose another MIDI clip before pasting to copy the phrase there. Paste is available when the phrase fits inside the destination clip range.

### Select and edit notes

Select an existing MIDI clip on the selected track, then press **Events** to open Clip View and enter **NOTE SELECT**. Events works in both Session and Arrangement.

Pads select notes by pitch. Press a pad to select its notes; press other pads to add pitches, or press a selected pad again to remove it. The layout follows Pad Mode or Keyboard.

Press the encoder on **Note Select** to select all notes in the clip. Turn the encoder to select individual events across those pitches. Hold Shift while turning to extend or shrink a range. Release Shift and turn again to select a single event.

Arrows choose **Note Select**, **Velocity**, **Chance**, **Velocity Range**, **Length** and **Note Active**. On a parameter page, the encoder edits the selected notes; Shift makes changes five times faster. Hold **Select** to navigate notes with the encoder, including Shift range selection. Release Select to return to the parameter. Select lights brightly while held.

Velocity ranges from 1 to 127 and changes by 1, Chance by 1%, and Velocity Range by 1. Multiple notes move by the same amount, preserving their differences; the whole selection stops when any note reaches a limit. The screen shows a value or a range for mixed values. Select notes to begin editing.

Length changes by 1/16 beat (a 1/64 note), or 5/16 beat with Shift, and is shown in beats. It ranges from 1/64 to 16,384 beats. Note Active turns selected notes on clockwise and off counterclockwise; the notes stay in the clip.

Encoder press resets the selected property: Velocity to 100, Chance to 100%, Velocity Range to 0, Length to 1/4 beat, or Note Active to On. Velocity Range is signed: with velocity 100, a range of -20 varies playback between 80 and 100; +20 varies it between 100 and 120. A short run of encoder turns is grouped for Undo.

On a parameter page, **Shift + pad 11 (Copy)** copies all five properties; **Shift + pad 12 (Paste)** applies them to the selected target notes. Notes are matched by time, then pitch, one target per copied note. The destination keeps its pitch and position. You can paste repeatedly, including into another clip, until Live or the script restarts. Each paste is one Undo action.

On **Note Select**, **Shift + pad 11 (Copy)** copies the selected notes, including their relative timing, length, velocity, chance and velocity range. **Shift + Variation** opens **CLIP POSITION**. Turn the encoder to choose the insertion position on the clip grid, or hold Shift to move four grid steps at a time. The position appears on Mikro's OLED. **Shift + pad 12 (Paste)** inserts the copied notes there as one Undo action and selects the new notes. Paste lights when the copied phrase fits inside the clip's loop or start/end range. **Variation**, with or without Shift, returns to Events. The clipboard is available across clips until Live or the script restarts.

**Erase** deletes the selected notes. Shift + pads applies the printed editing commands. Press Events again to return to playing. Changing tracks or closing the Clip editor exits Events.

In Events, **Shift + pad 9 (Clear)** also deletes the selected notes.

## Editing with Shift

Hold Shift in Pad Mode, Keyboard or Step to use the commands printed on the pads. Available commands light dim white and flash when pressed.

| Pad | Command |
| --- | --- |
| 1 / 2 | Undo / Redo in Live |
| 5 / 6 | Quantize / Quantize 50% |
| 7 / 8 | Nudge left / right |
| 13 / 14 | Semitone down / up |
| 15 / 16 | Octave down / up |

Edits use the MIDI clip open on the selected track. They affect selected notes, or **all notes in the clip if nothing is selected**. Undo and Redo use Live's global history.

With the clip grid enabled, Quantize moves notes to the current clip grid and Quantize 50% moves them halfway to it. Nudge moves by half a grid division. Transpose moves by 1 or 12 semitones, including with Scale Mode on. Each edit is one Undo step.

In Events, use **Clear** to delete selected notes. On **Note Select**, **Copy** copies notes and **Paste** inserts them at **CLIP POSITION**. On a property page, Copy and Paste transfer the five note properties.

## Volume and tempo

| Mode | Encoder | Shift + encoder | Encoder press |
| --- | --- | --- | --- |
| Volume | 0.5 dB steps | 0.1 dB steps | Reset to 0 dB |
| Tempo | Whole BPM | Whole BPM | — |

The screen shows Live's current value. Press the mode button again to return to the previous encoder function.

## Browser

Press **Browse** to navigate Live's browser:

- Turn the encoder to move one item; hold Shift to jump six.
- Press the encoder to enter a category, expand/collapse a folder or load the selected device or preset.
- **Shift + encoder press** returns to Library.
- Loading a preset, clicking outside the browser or pressing Browse again leaves this mode.

**Favorites** adds or removes the selected item from Live's first, red Collection. The button is bright for items already in that Collection. Its indication uses preset filenames, so identically named presets can share the same light state.

## Pattern: launch clips

Press **Pattern** for a 4-by-4 Session grid: columns are tracks and rows are scenes. Pads use clip colors; playing clips are bright, queued launches blink and recording is red.

Press a filled pad to launch its clip, or an empty pad to select a slot. Hold **Select** and press a pad to select a slot and open an existing clip in the editor. While Select is held, available empty slots are dim white and the selected slot is bright.

Turn the encoder to scroll scenes; **Shift + encoder** scrolls four tracks at a time. This also works while holding Select.

**Duplicate** duplicates the selected clip using Live's Session Duplicate command. **Erase** deletes the selected clip. Select a clip with **Select + pad** or with the mouse; both buttons are dark for an empty slot.

Hold **Shift** for track Stop: only the bottom four pads are active, one per column. Bright red means playing; dim red means stopped. Press a pad to stop that track's clips, including those outside the visible grid. Release Shift to return to clip launching. Select takes priority if both are held.

Launch and stop actions follow Live's quantization. Press Pattern again to return to the previous mode.

## Scene: launch rows of clips

Press **Scene** to launch four scenes from the rightmost pad column, top to bottom. Turn the encoder to scroll scenes. Pattern and Scene share the same frame position.

A scene launches across all its tracks, including those outside the frame. Scene colors, bright playback indication and blinking queued launches follow Live. Press Scene again to return to the previous mode.

## Step sequencer

Choose a sound in Pad Mode or Keyboard, then press **Step** with a MIDI clip open or an empty Session slot selected on that MIDI track. In Session, selecting only the track also works when its slot in the selected scene is empty.

Each pad toggles a step at the current clip grid resolution. On an empty slot, the first step creates and immediately launches a one-bar MIDI clip. Turn the encoder to move through 16-step pages. Occupied steps are lit; the playing step is bright white.

Hold **Shift + Follow (Grid)** and turn the encoder to choose 1/4, 1/8, 1/16 or 1/32, including triplets. Release either button to leave Grid. Changing the grid leaves existing notes in place.

Hand-played notes appear at their nearest step and retain their original timing and velocity. Pressing an occupied step removes its notes at the selected pitch, including multiple hits assigned to that step.

Hold **Select** to audition and choose another sound:

- From Pad Mode, the encoder changes 16-note banks; press it to reset to the default bank.
- From Keyboard, pads follow its scale and the encoder changes Root Note; press it to reset the octave.

Release Select to return to steps, then release audition pads before using them as step buttons. Shift keeps the printed editing commands available.

**Duplicate** doubles a looped clip. The Smart Strip shows the clip overview, editing page and playback position.

Press Step again to return to the mode you entered from, including Pattern or Scene. Changing the selected clip or track exits Step; closing an existing clip's editor also exits it.

## Plug-in parameters

Press **Plug-in** to control the selected device on the current track. Press it again to return. Pads keep their current playing mode.

| Control | Action |
| --- | --- |
| **Left / Right** | Select the previous or next parameter. |
| **Shift + Left / Right** | Select the previous or next device in the chain. |
| **Encoder** | Change a continuous parameter by 1/127 of its range; a discrete parameter by one choice. |
| **Shift + encoder** | Change parameters five times faster: 5/127 of a continuous range or five discrete choices. |
| **Encoder press** | Reset the selected parameter to its default, when Live provides one. |
| **Smart Strip** | Set the selected parameter directly. The LEDs show its position; the left LED stays on at minimum. |

The display shows the parameter name and its value in Live's units. Device names appear briefly when switching devices. Selecting another device with the mouse also changes the controller's target.

Press the encoder to restore a continuous parameter's default when Live provides one. Releasing the strip keeps the chosen value. The strip follows parameter changes made with the encoder, mouse or automation.

For third-party plug-ins, expose the controls you want through Live's **Configure** panel. Shift + arrows navigates each Rack and the devices in its selected chain, including a Drum Rack's selected sound. Mouse selection and Live's blue hand also update the control target.

## Note Repeat

In **Pad Mode**, hold **Note Repeat** and play pads to repeat their notes. Use the arrows to choose Rate or Swing, then turn the encoder. Holding **Swing** also gives direct access to swing.

Rate ranges from 1/1 to 1/128, including triplets marked **T**; the default is 1/16. Swing ranges from **50% (straight)** to 75% for straight rates.

Repeat follows Live's tempo and playback grid. With transport stopped, it runs at the same tempo using a local clock. Press harder or ease off to change subsequent repeat velocities. Fixed Vel and 16 Vel keep their assigned values. Live records the generated notes with the track's normal Arm settings.

**Shift + Note Repeat** pins Note Repeat so you can release the button. Release Shift and press **Note Repeat** again to turn it off. Hold pads to repeat their notes and release them to stop. While Shift is held, a bright Note Repeat button means the mode is pinned.

Unpinned Note Repeat ends when you release its button. Track changes, pause or disconnection also stop it and clear pinning. Use Note Repeat in Pad Mode and Arp in Keyboard.

## Arpeggiator in Keyboard

In **Keyboard**, press **Note Repeat** to enable Arp or reopen its settings. Press it again while those settings are shown to turn Arp off. Arp plays held pads as a sequence. Use the arrows and encoder to adjust:

| Parameter | Values |
| --- | --- |
| Rate | 1/1 to 1/128, including triplets; default 1/16 |
| Type | Up, Down, Up-Down, Played, Chord; default Up. Chords also offers Strum. |
| Octaves | 1-8; default 1 |
| Gate / Length | Gate: 1–100%, default 50%. With fixed Keyboard Arp note length selected, Length adjusts duration in milliseconds. |
| Swing | 50-75%; default 50% |
| Rhythm (beta) | 64 eight-step patterns; default 01 (all steps play) |

**Shift + Note Repeat** toggles **Latch** while Arp is enabled. It keeps the chord playing after you release the pads; play a new chord to replace it. While Shift is held, a bright Note Repeat button means Latch is on. Each note keeps its initial strike velocity.

On **Rhythm (beta)**, the screen shows eight cells: filled for a hit, hollow for a rest. Each cell lasts one Rate division. Pattern 01 plays every step; 09 is Tresillo and 10 is Cinquillo.

Played follows pad order; Chord repeats all notes together. Up-Down avoids repeating its endpoints. Octaves extends the pattern upward.

Press **Keyboard** to adjust root and scale while Arp continues. Volume, Tempo and Grid also remain available. Leaving Keyboard for Pad Mode, Step, Pattern, Scene, Events or Browse stops Arp. Track changes, pause and disconnection clear Latch.

For a fixed Keyboard Arp duration, turn on **Fixed Keyboard Arp note length** on Manager’s **MIDI** page, then set **Note length (ms)**. Turn the switch off for tempo-relative duration. This setting changes MIDI note length; your instrument’s release controls the sound after note-off.

In **Chords**, the additional **Strum** and **Direction** pages set the roll duration and order. **Strum** as Type plays one roll for each pad strike. **Chord** as Type repeats rolled chords on the grid. See **Playing instruments > Chords**.

Live records the generated notes with its normal Arm and monitoring settings. Arp and drum Note Repeat keep separate settings until the app exits.

## Pitch and Mod

In Pad Mode and Keyboard, **Pitch** assigns the Smart Strip to pitch bend and returns to center on release. **Mod** sends CC1 and keeps its value after release. Press the active button again to turn that strip mode off.

The instrument determines bend range and modulation response. Track changes or pausing reset both. Step uses the strip for its overview; Browse and Events suspend Pitch/Mod.

## Velocity and mixing

**Fixed Vel** toggles constant pad velocity using the saved value, which defaults to 127.

**Shift + Fixed Vel** toggles **16 Vel**: all pads play the selected sound, from velocity 1 on pad 1 to 127 on pad 16, with increasing brightness. Select a sound first. Fixed Vel and 16 Vel replace each other; changing tracks or Drum Racks exits 16 Vel.

**Mute** and **Solo** affect the selected instrument or audio track. Solo respects Live's Exclusive Solo setting. Use Solo and Volume on Return tracks, and Volume on Main.

## Connection tips

- Arp Rhythm and track navigation are beta features.
- With several Drum Racks, select the intended device or chain in Live.
- Pad flashes follow Simpler activity, clip notes and configured MIDI inputs.
- After switching to MIDI mode, return to native mode and choose **Retry MIDI** in the tray.
- If the script disconnects, Manager releases generated Live notes and returns to standalone controls when controller access is available.

For connection details, open **Data > Logs > View report** in Deluxe Mikro Manager. Use **Save support report** to save a local file you can review and send to support.
