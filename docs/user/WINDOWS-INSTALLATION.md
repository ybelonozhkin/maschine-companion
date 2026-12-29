# Windows connection and settings

Open Deluxe Mikro Manager from Start and connect Mikro by USB. On **Controller**, turn off **Controller standby** to play. This page also contains screen, pad color and Maschine button preferences. **Pause manager** and **Language** are in the navigation pane.

## Installing the GitHub version

Download the Windows x64 Setup EXE from [GitHub Releases](https://github.com/ybelonozhkin/maschine-companion/releases). Choose the Store or GitHub version for this Windows account. Quit a running copy from the tray before installing.

**Why does Setup show Microsoft terms?** The settings window uses Microsoft Windows App SDK. Setup includes its runtime so the window can open on your PC. Review the terms shown in Setup and accept them to install these components. The Manager source code remains under MIT. You can read the [Microsoft terms](../../LICENSES/windows-app-sdk-terms.txt) again in **About > Licenses**.

Setup installs for your account and adds Deluxe Mikro Manager to Start. If Setup asks for Microsoft Visual C++, install the [x64 v14 runtime from Microsoft](https://aka.ms/vs/17/release/vc_redist.x64.exe) and run Setup again.

## MIDI connection

On **MIDI**, choose the channel, aftertouch and Keyboard Arp note length. Your instrument receives notes through its **Deluxe Mikro Manager** MIDI input.

If the app shows **MIDI connection unavailable**, select **Retry MIDI**. If the problem continues, install available updates in **Windows Settings > Windows Update**, restart Windows, then try again. Open **Data > Logs > View report** for connection details.

For support, use **Copy details** in the report, or choose **Data > Logs > Save support report** to save a text file. Review the file before sending it.

## Live integration

Save your work and close Live. In Manager’s **Ableton Live** page, check the **Ableton User Library** location, using **Choose User Library…** if needed. Select **Install or update script**. Reopen Live and set a Control Surface row to **Deluxe Mikro Manager**, Input **Deluxe Mikro Manager**, Output **None**. **Setup steps** opens the full instructions.

## Your settings

Settings and logs are stored for your Windows account. Open **Data > Settings folder > Open folder** to find settings. **Start up > Start with Windows** starts the app in the background at sign-in.

To import settings, select **Import…** under **Data > Previous settings**, then choose the folder from the earlier installation. Manager checks the files and backs up your current settings before importing. It then closes. Reopen it to use the imported settings.

Choose your language with **Language** in the navigation pane. In a compact window, expand the navigation pane to reach it.

## Updates and removal

Microsoft Store updates the Store edition. For the GitHub edition, quit Manager and run the new installer. Both update paths keep your settings. The GitHub uninstaller leaves settings and logs in %LOCALAPPDATA%\Deluxe Mikro Manager\Desktop.

Before uninstalling the Store edition, copy settings you want to keep from **Data > Settings folder**. Windows removes Store-managed app data during uninstall. MIDI backups remain in **Documents/Deluxe Mikro Manager/MIDI Autosave**, and the Live integration remains in your User Library.

To remove the Live integration, set its Control Surface row to **None** in Live, then close Live. Remove **Remote Scripts/Deluxe_Mikro_Manager** from your User Library.
