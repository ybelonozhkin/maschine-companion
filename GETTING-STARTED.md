# Quick start

Deluxe Mikro Manager lets you play software instruments with Maschine Mikro MK3 and use its controls in Ableton Live. NI software is optional for standalone playing. Your instrument app supplies the sound.

## Play an instrument

1. Open Deluxe Mikro Manager from Start and connect Mikro by USB.
2. On **Controller**, turn off **Controller standby**.
3. In your instrument, enable **Deluxe Mikro Manager** as a MIDI input. In a DAW, arm the instrument track or enable monitoring.
4. Press **Pad Mode** for a bank of notes or **Keyboard** for a scale layout. Turn the encoder to change the bank or the keyboard setting shown on Mikro.

For ordinary playing in Live, enable **Track** for the **Deluxe Mikro Manager** input and route it to an instrument track.

If Mikro shows NI’s MIDI mode, press **Shift + Maschine** to return to native mode. Then select **Deluxe Mikro Manager** as your instrument’s MIDI input.

## Connect Ableton Live controls

1. Save your work and close Live.
2. In Deluxe Mikro Manager, open **Ableton Live**. Check the **Ableton User Library** location. Use **Choose User Library…** if you need to select it.
3. Select **Install or update script**.
4. Open Live’s Settings and find the MIDI control-surface settings. Set a row to Control Surface **Deluxe Mikro Manager**, Input **Deluxe Mikro Manager**, Output **None**.
5. Enable **Track** for that MIDI input. Arm or monitor an instrument track to play it.
6. In Deluxe Mikro Manager, turn on **Automatically connect to Ableton Live**.

The controls connect when the script is ready. Manager waits while you hold notes, run Arp, play a local pattern or record locally. Finish the current activity to allow the switch. When Live closes, standalone controls return.

To keep standalone controls while Live is open, turn off **Automatically connect to Ableton Live**. The installed script continues to provide track-based handoff with Maschine plug-ins. See **Using Ableton Live > Using Maschine with Live**.

## Standby and pause

**Controller standby** keeps Mikro idle with a softly lit Maschine button. Turn the switch off to play. While Manager controls Mikro, hold **Maschine** to return to standby.

By default, holding **Maschine** in standby starts playing again. In **Controller > Maschine button**, use **Hold in standby** to choose **Start playing** or **Open selected app**, and adjust **Hold time (seconds)**.

**Pause manager** temporarily releases controller access. Turn it off to let Manager request access again. The switch is in the navigation pane alongside **Language**. Standby and automatic Live connection keep their settings while Manager is paused. Restarting the app clears a manual pause.

Closing the window keeps Manager running in the tray. Open the window from Start, double-click the tray icon, or choose **Settings** in its menu. **Quit app** closes Manager. **Start up > Start with Windows** starts it in the background at sign-in.

## Your patterns

With standalone controls, **Play**, **Stop** and **Rec** control the local pattern. With Live controls connected, these buttons control Live’s transport.

Local patterns that you record or edit are saved automatically as MIDI in **Documents/Deluxe Mikro Manager/MIDI Autosave**. Open **Data > MIDI pattern backups > Open folder** to find them. In the tray, **Step sequencer > Save MIDI file…** exports another copy to a location you choose. Open a MIDI file in your music app to continue editing it.

## Settings and help

Use **Controller** for standby, screen and playing preferences; **MIDI** for channel, aftertouch and Keyboard Arp note length; and **Ableton Live** for the integration. **Start up** controls Windows startup. **Data** contains recordings, logs and settings import. **About** contains version information, privacy and licenses. Clock options are in the tray’s **MIDI** menu.

Choose your language with **Language** in the navigation pane. **System default** follows your Windows language when a matching translation is available.

When a connection needs attention, the window shows the relevant action. For troubleshooting, open **Data > Logs > View report**. Use **Save support report** to save a local text file you can review and send to support.

Open **Playing instruments** for standalone hardware controls or **Using Ableton Live** for Live controls.
