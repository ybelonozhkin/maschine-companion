# Privacy information

Publisher and data controller: Yury Belonozhkin, publishing as Accelerator Deluxe. Privacy and support contact: acceleratordeluxe@gmail.com.

Deluxe Mikro Manager processes controller input and keeps settings, musical patterns and diagnostic records on your device. You choose when to save or share a support report.

## Information used on your device

Controller serial numbers associate settings with your Mikro. Preferences include MIDI channel, layout, screen brightness, clock and language. Controller input is processed to produce MIDI and controller feedback.

The local Step pattern contains notes, velocity and duration. Its MIDI backups are saved automatically in **Documents/Deluxe Mikro Manager/MIDI Autosave**. Recording into the local pattern follows the **Rec** control.

Diagnostic logs contain the app version and build, timestamps, Windows and MIDI status, controller identifiers and connection/error details. They can also contain file paths, application/process names and musical context reported during troubleshooting. A crash record contains the app/build identity and an exception description with its stack trace.

The Live integration reads relevant Live preferences and User Library metadata. Its installer copies the bundled integration into the User Library you select and keeps a backup of the previous integration there. The app observes relevant running processes to coordinate controller access and the selected standby application.

**Data > Logs**, **Data > Settings folder** and **Data > MIDI pattern backups** open your local records. Settings-window failures can also be recorded in your Windows account's local Deluxe Mikro Manager Settings folder.

## Purpose, storage and retention

Controller data and preferences support the musical functions you select. Limited diagnostic records support operation and troubleshooting. Settings remain until you change or remove them. MIDI backups remain until you remove them.

Each manager/settings diagnostic session keeps a bounded log, approximately 2 MiB. Up to ten recent session logs and five recent crash records are retained in each diagnostic location. Records older than 30 days are removed when a new log or crash record is created. You can remove local records yourself; close the app first to release open log files. Legacy logs from earlier development builds may remain until you remove them.

Files use the access permissions of your Windows account. Windows backup or OneDrive may synchronize Documents according to your Windows settings.

## Support reports and other services

**Data > Logs > Save support report** saves a local text file containing the app/build information, current connection details and bounded excerpts from recent diagnostic records. Known controller identifiers, personal paths and email-like strings are masked. Review the saved text and choose what to share with support. Musical MIDI backup files and settings files remain separate from this report. The publisher receives only material you choose to send through a support channel.

USB/HID, MIDI, NI coordination and the Settings named pipe are local connections. The Live script and manager exchange messages over localhost UDP. For Store installations, Microsoft Store supplies installation, updates and any Microsoft diagnostic reporting according to your Windows settings and Microsoft's privacy terms. Microsoft's reports are separate from locally saved support files.

## Your choices and removal

You control recording, optional Windows startup, controller settings and sharing of diagnostic files. You can inspect and remove your local files. Contact the publisher about a support message or file you have sent, including requests to access, correct or delete personal information held for that support request.

Uninstalling the Store version removes package-managed app data. Uninstalling the GitHub version keeps preferences and logs in %LOCALAPPDATA%\Deluxe Mikro Manager\Desktop. You can delete this folder after uninstalling. MIDI exports/autosaves and the integration or backups in your Live User Library remain in the locations you selected. Separately saved support files and records outside package-managed storage remain available for you to keep or remove.

## Data protection rights

For personal information held by the publisher, you can request access, correction,
erasure, restriction or portability where the relevant legal conditions apply.
You can object to processing based on legitimate interests. Contact
acceleratordeluxe@gmail.com to exercise these rights or ask about a support request.
Providing support contact details is voluntary; an email address lets the publisher reply.

You can also lodge a complaint with a data protection supervisory authority,
including the [Berlin Commissioner for Data Protection and Freedom of Information](https://www.datenschutz-berlin.de/buergerinnen-und-buerger/beschwerde/einreichen-einer-beschwerde/).
