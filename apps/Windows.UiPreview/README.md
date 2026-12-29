# UI preview

Independent, experimental WinUI 3 interaction preview for Deluxe Mikro Manager. It has its own tray icon and a **UI preview** window title. Closing the window hides it to the tray; **Quit preview** exits it.

Build and open only this UI:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-UiPreview.ps1
```

The script restarts only the preview, reuses incremental build output and creates a **Deluxe Mikro Manager UI Preview** desktop shortcut. It does not build the manager, music engine, Android app or Store package. The first restore installs the same pinned WinUI packages plus the .NET Windows Desktop runtime. Subsequent builds reuse them.

All switches and preferences are in memory and reset on exit. Controller and Ableton discovery are simulated; use **Preview scenarios** in the tray menu to switch the sample states. Folder selection records a path only in memory. Install, import and data buttons display previews without changing files or configuration. Website links display their URL inside the preview. Internal guides use the product's real renderer and return to the page that opened them, with history for nested license links.

**Settings…** in the tray opens **Start up**. Language selection stays in the navigation pane. **Data > Logs > View report** opens a simulated diagnostic snapshot. Controller button preferences remain visible on **Controller**; **Leave standby** describes returning to the controller's playing controls.

The project shares the production window, theme resources, guide renderer, localization model and tray artwork. Candidate page composition and the in-memory client live here separately. No manager/Engine/Live project reference or connection to the running product is used. This project is deliberately excluded from the production solution and Store packaging.

For local UI smoke checks and screenshots, pass `-SmokeDir <local directory>` to the build script. The preview remains open after checks.
