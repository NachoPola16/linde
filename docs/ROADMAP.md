# Restoring a whole desktop layout

Version 1.2.0 recovers window positions when the same monitors return, for pinned windows or (opt-in) for every window, and can save a layout from the tray menu and restore it after a restart. Version 1.3.0 puts a window back where it was, and on the desktop it was on, when its app opens it again. Version 1.4.0 adds releases on tags and updates from inside the app. Version 1.4.1 updates a copy in place for the first time. Version 1.4.2 fixes the version the updater reported (it read the assembly name, which was always 0.0.0) and turns the prompt into a small card in the corner. Version 1.5.0 follows virtual desktops by name and position because Windows 11 26H2 issues new desktop GUIDs on every start.

## 1.5.0 — Virtual desktops across a restart

On Windows 11 build 26300 (26H2) the virtual desktops keep their names between restarts but receive new GUIDs. Windows considers a window that still carries an old GUID to be on the current desktop, so everything used to end up on the first one and saved anchors showed "Elige un escritorio disponible". Linde now stores, for every anchor and every saved layout entry, the desktop name and its 1-based position next to the GUID, and treats the GUID only as a cache of the current session. On read it keeps a GUID that still exists, otherwise resolves by name and then by position; anchors that cannot be resolved keep the old GUID so the panel can still warn about them. Old files are migrated on read and written in the new format on the first save. The layout is now saved automatically every five minutes (only with "place windows as apps open" on, ten minutes after start and with no placement in progress) and when the session ends, and windows that were already open are placed back 15 s and 60 s after start without asking.

**Resolved by design, still to be checked physically**: the restart failure. The unit tests simulate new GUIDs and old files; only a real sign-out/restart can confirm that this Windows build keeps the names and that every anchor and window lands on its desktop. The automated suite cannot reboot the machine. On 14 December 2026 the 1.5.0 build installed on the physical PC wrote its first automatic layout after ten minutes: 14 windows with `nombre` and `indice` for the three desktops, and the resident logged `Escritorios virtuales: 1 Personal …; 2 Proyectos …; 3 Estudios …`. The physical restart itself remains pending.

| Still to do | How to tell it works |
| --- | --- |
| **Check on real monitors**: mixed DPI, a remote session with another resolution and the physical cables. Sleep and wake, unplug and replug, minimized windows and positions kept per monitor arrangement are already checked (see below). | A transient single-screen state never overwrites the two-screen positions. |
| **Try placing windows as apps reopen** in real use: an app that reopens several windows by itself (VS Code, Firefox) should get each one back in its own place and on its own desktop, asking before an ambiguous match. 1.5.0 also places the windows that were already open at start, without asking. | Reboot, open apps in another order, two windows of one app on different desktops. |
| **Preview and per-app exclusions** for the saved layout. | A window deliberately left out stays where it is. |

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

- The panel is Spanish only.
- Error message boxes still use the standard Windows style.

## When to switch

Keep the existing layout manager active during development. Test automatic recovery with only one layout manager at a time. Once the three milestones pass in a VM, try Linde on the physical monitor setup with the other manager paused. Repeat sleep/wake, monitor disconnection and a remote session. Retire the other manager only after the hardware trial passes and a saved layout can be restored after sign-in. If the trial fails, turn off automatic layout recovery in Linde and resume the previous manager.

The first milestone is the smallest independent improvement. Automatic recovery needs more work because Windows can report several temporary monitor arrangements during one reconnect. The scope is restoring application windows. Browser shortcuts, taskbar positioning and relaunching closed applications are separate features. [PersistentWindows feature reference](https://github.com/kangyu-california/PersistentWindows#key-features)
