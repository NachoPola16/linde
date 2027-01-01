# Restoring a whole desktop layout

Version 1.2.0 recovers window positions when the same monitors return, for pinned windows or (opt-in) for every window, and can save a layout from the tray menu and restore it after a restart. Version 1.3.0 puts a window back where it was, and on the desktop it was on, when its app opens it again. Version 1.4.0 adds releases on tags and updates from inside the app. Version 1.4.1 updates a copy in place for the first time. Version 1.4.2 fixes the version the updater reported (it read the assembly name, which was always 0.0.0) and turns the prompt into a small card in the corner. Version 1.5.0 follows virtual desktops by name and position because Windows 11 26H2 issues new desktop GUIDs on every start. Version 1.6.0 adds eight interface languages and stops asking where a window goes when the window is simply new. Version 1.6.1 stops a shutdown from emptying the saved layout. Version 1.7.0 adds named layouts, a restore preview with undo, excluded programs and opening the programs that are missing.

## 1.9.0 — Windows stay where you open them

- **A window opened later stays on the current desktop**: its position and size still come back. It returns to its saved desktop in the first five minutes after signing in, with **Abrir los programas que faltan**, with a restore, or always with the new setting **Devolver siempre las ventanas a su escritorio** (off by default), which also shows a notification saying where the window went.
- **A pending pin no longer takes a new window** of a program that stayed open: position and "only candidate" only count when the program started after the pin lost its window.
- **Pin window…** lists the windows of every desktop, with program and desktop.
- **Open windows** in a third column of the panel, each row with its own Pin button (double-click and Enter too); only the current desktop unless **Show all desktops** is ticked (saved).
- **Rectangles outside every monitor** are not saved or restored (the helper case below).
- **Win+Alt+A** shows what it pinned or unpinned; **Esc** closes the panel; screen readers read the program and desktops of each row; the focused button is outlined.

**Where it stands (1 January 2027).** The unit tests, the 27 checks of `pruebas-vm.ps1` and the cases with two virtual desktops pass in winlab, and 1.9.0 runs on the physical PC. Not published yet: it needs the `v1.9.0` tag. Still to check on the physical PC: screens off and on, a monitor unplugged, a remote session. The new translations have not been read by native speakers.

## Investigate off-screen helper windows (30 December 2026)

Fixed in 1.9.0: `Disposicion` ignores any rectangle that touches no monitor when recording, saving and loading.


Linde 1.8.1 restored an Electron game to a 116 × 108 rectangle at (−32008, −32000) about 700–800 ms after its main window appeared. The game used an invisible 100 × 100 helper at (−32000, −32000) to keep an interactive wallpaper behind other apps. Both windows shared the executable, class and title. The game process stayed alive. With just that saved entry removed, the unchanged executable opened normally.

Reproduce in winlab with a disposable layout. Show a transparent helper with the same title as the main window, minimize it, save the layout with only the helper open, then restart the app without the helper. Check both automatic and manual restore. Also load a previously saved invalid entry. Inspect `Disposicion.Elegible`, `Guardar` and `Colocar` before deciding where to filter. Preserve a minimized window's valid normal bounds and allow negative coordinates on monitors to the left or above the primary display. Test that a bad helper rectangle cannot displace an earlier valid entry or move a newly opened window to another desktop. The game now marks its helper as an untitled toolbar. The general case in Linde remains open.

## 1.8.1 — A restart keeps what was saved at shutdown

- **The layout saved at shutdown no longer drops a window's desktop or writes it twice**: saving looked at open windows twice and asked Windows for each desktop during sign-out. When a program vanished between the two passes, its fresh entry had no desktop and the old entry was kept too, or the fresh one replaced it without desktop. A single pass now records each window and the programs that have one, skips windows whose program is already gone, and when Windows does not answer for the desktop, keeps the desktop, name and position of the window's earlier entry.
- **An entry without a desktop no longer makes a clear place ambiguous**: when every saved match has the same rectangle, the entries that know their desktop decide; the window goes back there, desktop included. Only two different known desktops still leave it where it opened. This is what left VS Code's `pu.png` unmaximized after the restart of 25 December.
- **The mouse wheel no longer changes a closed drop-down**: passing the wheel over a closed list, such as Language in Settings, leaves its value alone; inside an open list it still scrolls.

**Where it stands (25 December 2026).** PersistentWindows was uninstalled from the physical PC after its real restart on 25 December showed the two problems above; the patched 1.8.1 replaces it there. The unit tests and end-to-end checks pass, and a real restart of the winlab VM with three open windows (one maximized) brought all three back to their saved places and desktops, with no ambiguous entry in the log. Still to check on the physical PC: screens off and on, a monitor unplugged, another restart, a remote session, and the tray entries and command line. The new translations have not been read by native speakers.

## 1.8.0 — Pause, leave alone, go back

- **Pausar Linde** in the tray: nothing is moved or saved on its own until resumed; pins stay.
- **No tocar estos programas** in the tray, and excluded programs are now also left alone after a display change.
- **Solo cuando el programa acaba de arrancar** (off by default): new windows of a program already running stay where they open.
- **Volver a como estaba**: hourly and daily copies of the automatic layout, restored with the usual preview.
- **Command line**: `--guardar`, `--restaurar`, `--pausar`, `--reanudar`.
- **Window order of every window** comes back after a display change when unpinned windows are recovered, which was the last thing PersistentWindows did and Linde did not. The current desktop is reordered at once, the others when next visited.

**Where it stands (22 December 2026).** The unit tests and 21 end-to-end checks pass in the winlab VM. On the physical PC 1.8.0 runs on its own since that day, with PersistentWindows closed and its sign-in task disabled but not uninstalled; it records and saves the layout without errors. Still to be checked there: screens off and on, a monitor unplugged, a restart of Windows, a remote session, and the new tray entries and command line. The new translations have not been read by native speakers.

## 1.7.3 — Saved places that stay saved, and no dialog when a window opens

A review of the code against the real log and layout of 16–22 December 2026.

- **Opening a window never brings up Linde**: the "where was it?" dialog is gone. When several different saved places fit a new window it stays where it opened; when they are the same place it goes there.
- **Minimized windows are saved** (and undone). Saving used to skip them and drop their earlier entry, so each automatic save could forget them.
- **A badly written entry or a busy file no longer costs the layout**: only that entry is skipped, a locked file is waited for, and the `.anterior.xml` copy is no longer overwritten with a damaged one.
- **Store apps keep their place after an update**, although their folder carries the version number.
- **Closed programs are forgotten after 90 days** in the automatic layout; before, they piled up for ever.
- **Explorer restarts no longer raise an exception** while pins are being checked.
- A cancelled shutdown no longer skips the save at the next one, a sign-out with the screens off keeps the last good layout, and the log is rotated instead of deleted.

## 1.7.2 — A readable program name for Firefox

- **A readable program name for Firefox**: Windows knows Firefox only by a hash, so the second line of a pinned window showed `308046B0AF4A39CB`. A hash-like id is now replaced by the process name of the open window (or the window class when it is closed), and the "Desktop" ending of packaged apps is dropped ("WhatsAppDesktop" becomes "WhatsApp").

## 1.7.1 — Pinned windows say what they are

- **Pinned windows say what they are**: each row of the panel now has a second, quieter line with the program and the desktops it appears on ("Firefox · Personal, Proyectos"), so two windows with the same title (several Firefox windows showing the same tab) can be told apart. "Rename…" still lets you give any of them your own name.

## 1.7.0 — Layouts you can name, preview and undo

- **Excluded programs**: Settings has a new "Excluded programs…" button with a list of every program the saved layout knows or that has a window open now. The windows of a ticked program are not saved, not read back and not moved by the saved layout (pinned windows are not affected: the pin decides). Stored as `<excluido>` entries in `ajustes.xml`.
- **Preview before restoring the saved layout**: "Restaurar disposición" in the tray lists the windows that would move, with their desktop; untick any to leave it where it is. The matching is the same as before, split into `PlanRestaurar` and `Aplicar`.
- **Messages in Linde's style**: the six message boxes (second copy, cannot open, panel errors…) are now Linde's own dialog instead of the standard Windows one.
- **Undo last restore**: the tray menu can put back the windows the last restore moved, exactly where they were just before it.
- **Named layouts**: tray menu > "Saved layouts" keeps any number of layouts under a name (one file each in `disposiciones\`), each with Restore (with the same preview), Replace with the current layout and Delete, plus "Save the current layout as…". Prompted by what PersistentWindows (snapshots) and DisplayFusion (window position profiles) offer.
- **Open the missing programs**: from the tray menu (or from any saved layout) Linde lists the programs of the layout that have no window open and can be started, with boxes to untick; the existing "place on open" puts their windows where they were. Apps start without their documents.
- **Optional shortcuts**: Win + Alt + S saves the layout and Win + Alt + R restores it (with the preview). Off by default, switched on in Settings.
- **A damaged layout file no longer blocks saving**: it is set aside as `.corrupta.xml` and the previous automatic copy (`.anterior.xml`) takes its place when it is sound.
- Every help line in Settings now wraps inside the dialog in any language.
- **Tray tooltip** says when the layout was last saved automatically and how many windows it held.
- **Translation check**: `pruebas.ps1` fails when a text with arguments drops one in some language or two controls of Settings share an Alt letter (it found two clashes in German and Italian).
- Tests run in the winlab VM (see `_herramientas/winlab`), not on the physical PC, where PersistentWindows and FancyZones make the position checks flaky.

## 1.6.1 — A shutdown no longer empties the saved layout

The first real restart with 1.6.0 (17 December 2026) resolved the virtual desktops by name correctly, but almost no window was put back: the layout saved when the session ended held only 4 windows (13 five minutes earlier), because Windows had already closed most apps, and saving replaced the whole section for those monitors. Now saving keeps the places of programs that have no window open at that moment (the log says "+ N de programas cerrados"), so only programs that are running refresh their places. The internal `Windows.UI.Core.CoreWindow` windows (input panel, the inner half of Settings) are no longer saved or placed: they made "Settings" jump between two places. Each start pass now logs how many windows it placed, left alone or found ambiguous. Tests: `pruebas.ps1` (run in the winlab VM) covers kept places, no duplicates and the CoreWindow filter. **Still to check**: a real restart with 1.6.1 (look for "Arranque, pasada" lines in the log).

## 1.6.0 — Languages, and no question for a new window

- **Languages**: German, English, Spanish, French, Italian, Brazilian Portuguese, Japanese and Simplified Chinese, chosen in Settings (default: the language of Windows). All texts live in `Textos*.cs` (same design as Aldune: every language side by side, English as fallback); the log stays in Spanish. The installer offers the same languages except Chinese, which Inno Setup does not ship.
- **Placing a window as its app opens it** no longer offers every saved place of the program when the title matches none. A saved place is offered only for the same title, for the same title apart from its first segment (the open file in an editor), or, when nothing matches, for the program's only free place and only within a minute of the program starting. Places of windows that are still open are never offered, so a new VS Code window no longer raises the "Colocar la ventana" question. A window whose title arrives late is looked at again after 2.5 s (this retry never placed anything before).
- Every dialog now carries Linde's icon instead of the framework default.
- **A restart in the middle of a session no longer moves windows.** The passes that put back windows already open at start (15 s and 60 s) now run only when Windows itself started less than 20 minutes earlier (sign-in or restart). Before, restarting or updating Linde re-applied a layout up to five minutes old and sent windows back to the desktop they had been on. Quitting the resident (tray, update, `--salir`) now saves the layout, except within ten minutes of a session start, when windows may not have been reopened yet.

## 1.5.0 — Virtual desktops across a restart

On Windows 11 build 26300 (26H2) the virtual desktops keep their names between restarts but receive new GUIDs. Windows considers a window that still carries an old GUID to be on the current desktop, so everything used to end up on the first one and saved anchors showed "Elige un escritorio disponible". Linde now stores, for every anchor and every saved layout entry, the desktop name and its 1-based position next to the GUID, and treats the GUID only as a cache of the current session. On read it keeps a GUID that still exists, otherwise resolves by name and then by position; anchors that cannot be resolved keep the old GUID so the panel can still warn about them. Old files are migrated on read and written in the new format on the first save. The layout is now saved automatically every five minutes (only with "place windows as apps open" on, ten minutes after start and with no placement in progress) and when the session ends, and windows that were already open are placed back 15 s and 60 s after start without asking.

**Resolved by design, still to be checked physically**: the restart failure. The unit tests simulate new GUIDs and old files; only a real sign-out/restart can confirm that this Windows build keeps the names and that every anchor and window lands on its desktop. The automated suite cannot reboot the machine. On 14 December 2026 the 1.5.0 build installed on the physical PC wrote its first automatic layout after ten minutes: 14 windows with `nombre` and `indice` for the three desktops, and the resident logged `Escritorios virtuales: 1 Personal …; 2 Proyectos …; 3 Estudios …`. The physical restart itself remains pending.

| Still to do | How to tell it works |
| --- | --- |
| **Check on real monitors**: mixed DPI, a remote session with another resolution and the physical cables. Sleep and wake, unplug and replug, minimized windows and positions kept per monitor arrangement are already checked (see below). | A transient single-screen state never overwrites the two-screen positions. |
| **Try placing windows as apps reopen** in real use: an app that reopens several windows by itself (VS Code, Firefox) should get each one back in its own place and on its own desktop, leaving an ambiguous one where it opened. 1.5.0 also places the windows that were already open at start, without asking. | Reboot, open apps in another order, two windows of one app on different desktops. |

## What is already checked

- `linde\pruebas.ps1` keeps positions apart for each monitor arrangement: a transient one-screen state does not overwrite the two-screen positions.
- `linde\pruebas.ps1` also covers the 1.5.0 migration: desktop resolution by name and position with new GUIDs, a dead GUID replaced by the current desktop, anchors and layouts saved by earlier versions, migration written back with name and position, and the automatic-save guards.
- `linde\pruebas-vm.ps1` runs the real `linde.exe` in the winlab Windows VM with simulated display sleep and wake: a window moved while the screens are off goes back, one minimized by something else comes back, and one the user minimized stays minimized. Passed on 11 December 2026.
- The same script, in a VM with a Virtual Display Driver (two extra 800x600 monitors), unplugs and replugs them with `DisplaySwitch /internal` and `/extend` after 40 s on one screen: all three windows end where they were on the full arrangement. Without Linde, Windows alone also puts the windows back for an arrangement it already knows, so this test guards against Linde breaking that rather than proving it fixes it. The VM's own display offers a single 1280x800 mode.
- Not possible there: mixed DPI and a remote session. Those stay on the table above and need the physical setup.

- Monitors are recognised by model (the EDID manufacturer and product) and resolution, not by where Windows puts them. Each saved position remembers its monitor and the corner of that monitor, so the same screens in another arrangement still get their windows back (unit tests in `pruebas.ps1`; the VM with two identical virtual monitors tells them apart as `#1` and `#2`). Two identical monitors are told apart by their order from the left: swapping them swaps their windows. Layouts saved by earlier versions are still used when no saved layout matches the new signature.
- In the VM, Windows itself already moves windows with their monitors when the arrangement changes, so that test guards against regressions; the translation is proved by the unit tests.
- The saved layout remembers each window's virtual desktop, and the tests cover the matching an app reopening a window uses: each saved place goes to one window only, so two windows of the same program opened at once take different places, and a layout saved by an earlier version (no desktop) still moves windows without touching their desktops.
- The update path is covered without the network (`pruebas.ps1`): version comparison, a manifest that is too big, names another file, carries a bad hash or size or a version that is not newer is refused, a download with a wrong size or hash is deleted instead of run, an installer changed after the download is not launched, the uninstall key tells an installed copy from a folder, and a failed check only leaves a reason. The version it compares with is read from the file version the build sets; a test fails if it ever reads the always-zero assembly version again. `release.yml` refuses a tag that does not match the version compiled into the resident.
- An update between two real releases has run: a copy of 1.4.0 downloaded 1.4.1 from the published release, checked its SHA-256 and size, installed it silently and the setup started the resident again. The manifest of each release was matched against the file it names. The check that starts on its own stays silent, and only a check from the tray reports a result.
- `pruebas.ps1` stops a running Linde resident while it runs and starts it again afterwards: with placing-as-apps-open turned on, the resident moved the test windows and made the position checks fail at random.

## Smaller pending items

- Microsoft Defender false positives (19-12-2026, caught by the home SOC at severity "Grave"): the test build `Pruebas.exe` as `Behavior:Win32/Persistence.A!ml` and the installer `Linde-Setup-x64.exe` as `Trojan:Win32/Bearfoos.A!ml`. Both are heuristics (`!ml`) on an unsigned binary. The v1.7.2 installer was submitted to Microsoft as a false positive on 2026-12-20 (<https://www.microsoft.com/wdsi/filesubmission>), awaiting their answer. Consider code signing before the installer reaches other users.

## When to switch

Keep the existing layout manager active during development. Test automatic recovery with only one layout manager at a time. Once the three milestones pass in a VM, try Linde on the physical monitor setup with the other manager paused. Repeat sleep/wake, monitor disconnection and a remote session. Retire the other manager only after the hardware trial passes and a saved layout can be restored after sign-in. If the trial fails, turn off automatic layout recovery in Linde and resume the previous manager.

The first milestone is the smallest independent improvement. Automatic recovery needs more work because Windows can report several temporary monitor arrangements during one reconnect. The scope is restoring application windows. Browser shortcuts, taskbar positioning and relaunching closed applications are separate features. [PersistentWindows feature reference](https://github.com/kangyu-california/PersistentWindows#key-features)
