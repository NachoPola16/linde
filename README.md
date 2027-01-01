# Linde

Previously called Fijar Ventanas. Installing 1.2.0 or later over it keeps your pins.

**Keep a window on the desktops where you use it.** Put your music player on Work and Reading, leave it off Games, and keep the browser in front on Work even after clicking the player on Reading. Linde remembers your pins when you reopen an app and helps pinned windows return to their monitor when your displays wake up.

<p align="center">
  <a href="https://github.com/NachoPola16/linde/actions/workflows/windows.yml"><img alt="Windows package build" src="https://github.com/NachoPola16/linde/actions/workflows/windows.yml/badge.svg"></a>
  <img alt="Platform: Windows 11 x64" src="https://img.shields.io/badge/platform-Windows%2011%20x64-5a6b7a">
</p>

[Install](#install) · [Choose desktops](#choose-desktops) · [Settings](#settings) · [Updates](#updates) · [Use with PersistentWindows](#use-with-persistentwindows) · [Troubleshooting](#troubleshooting)

![A sample music player assigned to Work and Reading and excluded from Games](docs/images/panel.png)

## Install

Open the [latest release](https://github.com/NachoPola16/linde/releases/latest) and download **Linde-Setup-x64.exe** or **Linde-Portable-x64.zip**. Both packages run the same app. Builds that have not been released yet are on the [Windows packages build](https://github.com/NachoPola16/linde/actions/workflows/windows.yml) of main: sign in to GitHub to download the **Linde-Windows-x64** artifact, then unzip it.

| Package | Choose it when | How to start |
| --- | --- | --- |
| **Linde-Setup-x64.exe** | You want a Start menu entry and optional automatic startup for your Windows account. | Run the installer, then open **Linde** from Start. |
| **Linde-Portable-x64.zip** | You want the app and its rules together in a folder you can move or back up. | Extract the whole ZIP to a writable folder and open `linde\linde.exe`. Keep `portable.flag` next to it. |

Use one edition at a time. Exit the running copy from the tray before switching editions or uninstalling. The desktop integration targets Windows 11 x64, build 26100 or later, and has been exercised on build 26300.9974. The app uses Windows' built-in .NET Framework. The packages are unsigned.

## Choose desktops

1. Focus the window you want to pin and press **Win+Alt+A**. It initially appears on all desktops. Press the shortcut again on the same window to remove its rule.
2. Open **Linde** from Start, double-click the executable, or click its tray icon. The panel follows the language of Windows (German, English, Spanish, French, Italian, Portuguese, Japanese or Chinese; change it in Settings). To pin a window by name, click **Anclar ventana…** and choose it from the list, which shows the open windows of every desktop with their program and desktop. The panel also has a third column with the windows that are not pinned on the current desktop (tick **Show all desktops** to see the rest): press **Pin** on a row, double-click it or press **Enter**. A window pinned to a single desktop stays on that desktop.
3. Select the window, clear **Todos los escritorios**, check the desktops where it belongs, and click **Guardar cambios**. For example, check Work and Reading to make the window follow you between those two. When you visit Games, it stays on the last allowed desktop.
4. To remove an app that is currently closed, select its rule and click **Quitar anclaje**. If several similar windows match, use **Elegir ventana…** to identify the right one.

A window pinned to several desktops stays still while you move between them. With **Ctrl+Win+Left/Right**, Linde sees the shortcut first, so the window is already in place (or already gone) when the other desktop slides in. When you change desktop with the mouse, Task View or a gesture, it reacts a few hundredths of a second later.

A pin belongs to the window, not to its title: it stays on that window while it is open, even across restarts of Linde. After closing and reopening the app, Linde looks for it by title. A window with another title is only taken for it, by its position and size or because it is the only candidate, when its program has just started (or you have just signed in): a new window of a program that stayed open is left alone. Use **Elegir ventana…** when Linde cannot tell.

The list shows each window's current title. Press **F2**, double-click or click **Renombrar…** to give a pin a name of your own; leave the name empty to go back to the title.

Desktop selections survive renaming and reordering of desktops. A rule stores the desktop's name and its position, and uses the old identifier only as a cache while that desktop still exists. If you rename a desktop, the rule follows it; if you rename and reorder desktops while Linde is closed, select the destination again. If you delete all desktops assigned to a rule, choose a new destination in the panel. Selecting **Todos los escritorios** uses Windows' native per-window pin. The app also imports existing native per-window pins.

Rules survive a restart and are reapplied when the matching window appears. Enable startup at sign-in to make this automatic. Window positions and the order of overlapping windows are kept in memory for the current session, one set per group of connected monitors, recognised by model and resolution rather than by where Windows places them.

Linde saves the layout automatically while **Colocar las ventanas al abrirse donde estaban** is on: ten minutes after it starts, then every five minutes, and when you sign out. You can still use **Guardar disposición de ventanas** in the tray menu at any time, and **Restaurar disposición guardada** to put the open windows back. A layout matches each window by program, window class and title, and leaves the ambiguous ones where they are. It remembers each window's virtual desktop by name and position, so it survives the new desktop identifiers that Windows assigns after a restart.

With **Colocar las ventanas al abrirse donde estaban** on, a window that an app opens again goes back to its saved position and size, on the desktop where you open it. It also goes back to its saved virtual desktop during the first five minutes after signing in, when Linde opens it with **Abrir los programas que faltan** and when you restore a layout; **Devolver siempre las ventanas a su escritorio** does that every time, and a notification says where a window went. **Solo cuando el programa acaba de arrancar** limits that to programs started less than a minute before, so a new window of a program you are already using is never moved. Linde tries shortly after sign-in and again a minute later, and it never asks anything: when several different saved places fit a window, it leaves it where it opened. Pinned windows keep their pinned desktops. If a saved desktop no longer exists, the window stays where Windows opened it and the log records why. Rectangles outside every monitor (hidden helper windows) are never saved or restored. **Win+Alt+A** confirms with a notification, and **Esc** closes the panel. A new desktop starts empty: add it to a pin if you want a pinned window to follow you there.

## The tray menu

- **Pausar Linde**: no window is moved as it opens or after a display change, and the layout is not saved on its own, until you choose **Reanudar Linde** or restart it. Pins keep working, and you can still save and restore by hand.
- **No tocar estos programas**: tick a program and Linde leaves all its windows alone, both in saved layouts and after a display change. Pins decide for pinned windows. It is the same list as **Programas excluidos…** in Settings.
- **Volver a como estaba**: earlier copies of the automatic layout (at most one an hour: the last 24, plus the last one of each of the latest 7 days used). Choosing one shows what would move before moving it.

## Settings

Click **Ajustes…** in the panel or in the tray menu. The first four are on by default (starting with Windows reflects what is set now), and changes apply when you click **Guardar cambios**. The mouse wheel leaves a closed drop-down unchanged; it only moves the choice while the list is open.

| Setting | When it is off |
| --- | --- |
| **Activar Win + Alt + A** | The shortcut does nothing, including an external mapping to `linde-pin.exe`. You can still pin from the panel. |
| **Recordar el orden de las ventanas por escritorio** | Linde leaves the front-to-back order to Windows when you switch desktops. |
| **Recuperar la posición al reconectar pantallas** | Linde does not move windows after a display or unlock event. |
| **Colocar las ventanas al abrirse donde estaban** | Linde does not save layouts automatically or move windows as they open; only the manual **Guardar** and **Restaurar disposición de ventanas** actions do. |
| **Solo cuando el programa acaba de arrancar** (off by default) | Any window that matches a saved place goes there as it opens, including new windows of a program already running. |
| **Devolver siempre las ventanas a su escritorio** (off by default) | A window you open later stays on the desktop where you open it; only signing in, restoring a layout and **Abrir los programas que faltan** move windows between desktops. |
| **Recuperar también las ventanas sin anclar** (off by default) | Linde only recovers pinned windows. Turn it on to recover the position and the front-to-back order of every window, and then use it instead of other layout managers. |
| **Iniciar Linde al entrar en Windows** | Linde does not start by itself. It is kept in your user's `Run` key (Task Manager > Startup shows it), and the installer's Startup shortcut counts as on. Turning it off removes both. |

## Updates

Linde checks GitHub once a day, a few seconds after it starts, and now and then when you choose **Buscar actualizaciones…** in the tray menu or **Buscar actualización** at the bottom of **Ajustes**. The settings button answers in its own footer without closing the dialog. When a newer version is published a small card appears in the bottom right corner of the screen; **Actualizar** downloads the installer, checks it against the SHA-256 and size that the release announces, runs it silently and starts Linde again. If you choose **Más tarde**, nothing else happens until the next check.

The check is silent when there is nothing new or when it cannot reach GitHub, and the app keeps working offline as usual. A check you start yourself from the tray always answers, even when there is nothing to install or GitHub cannot be reached. A copy installed with the setup updates itself; a portable folder has nothing to install over, so it opens the release page instead, and you replace the folder by hand.

The downloads come only from `github.com/NachoPola16/linde/releases`, over HTTPS. The packages and the update manifest are unsigned: the hash proves the file arrived complete and is the one that release published, and the trust rests on the GitHub account. Read the changes of each version on the release page before updating if you prefer.

## Use with PersistentWindows

Linde can run on its own: turn on **Recuperar también las ventanas sin anclar** and it recovers the position and order of every window after docking, sleep or a monitor disconnect. In that case close PersistentWindows, so that only one of them moves each window. If you prefer to keep PersistentWindows for your general layout, leave that setting off.

The [layout recovery roadmap](docs/ROADMAP.md) covers saving all application windows, automatic recovery on monitor reconnect, and the tests to pass before switching to Linde alone.

Start with the defaults. Try a display sleep/wake cycle with one pinned window and one ordinary window. If both tools repeatedly reposition the same pinned app, add its executable to PersistentWindows' `-ignore_process` option. The exclusion affects **every window of that process**, including other windows of a browser or editor. The separate `-no_inherit_process` option controls layout inheritance for newly opened windows. [PersistentWindows command-line reference](https://github.com/kangyu-california/PersistentWindows/blob/master/Help.md)

## Troubleshooting

- **I cannot find the panel.** Open Linde from Start or run the executable again. Sign-in starts it quietly. The tray icon may be under Windows' **Show hidden icons** arrow. Closing the panel keeps the resident running. **Salir** in its tray menu exits it.
- **The shortcut does nothing.** Check that the resident is running, try with an ordinary window such as Notepad, then look for a shortcut conflict in the log. The app provides Win+Alt+A itself. If you use an existing PowerToys Keyboard Manager mapping, point it at the packaged `linde-pin\linde-pin.exe`.
- **A desktop disappeared.** Choose an existing desktop in the panel. A large Windows update can also change the undocumented shell interfaces the app uses. Include the Windows build from `winver` when reporting issues.
- **Every window came back on the first desktop after a restart.** Before 1.5.0, Linde and Windows both used virtual-desktop identifiers that Windows changes on every start; the windows kept the old identifiers, which Windows treats as the current desktop. 1.5.0 stores the desktop name and position instead. Check the log line `Escritorios virtuales` and the `nombre`/`indice` attributes in `disposicion.xml`; if you renamed and reordered desktops while Linde was closed, select the destinations again and save.
- **A Store app does not seem to start with Windows.** WhatsApp and other packaged apps may start minimized in the notification area; Windows Settings > Apps > Startup (or Task Manager > Startup apps) controls them, not Linde. Linde can only place the window once the app creates it, and the log line `Se apunta` shows when that happened.
- **A window moved after wake.** The final restore pass runs about 20 seconds after the display event. Compare its final placement with other window managers enabled. A pinned window that was minimized while the screens were off is brought back once per recovery; one you minimized yourself stays minimized. The log line `Se minimiza` says which program was in the foreground when something minimized a window. To exercise the restore sequence, run `linde.exe --simular apagar` followed by `linde.exe --simular encender`.

## Local data and privacy

| Edition | Rules | Diagnostic log |
| --- | --- | --- |
| Installed | `%LOCALAPPDATA%\linde\anclajes.xml` | `%TEMP%\linde.log` |
| Portable | `data\anclajes.xml` beside the resident executable | `data\linde.log` beside the resident executable |

Settings are saved as `ajustes.xml` and the saved layout as `disposicion.xml`, next to the rules; its earlier copies are in the `historial` folder. The layout is backed up as `disposicion.anterior.xml` before each automatic save, and its desktop entries carry both name and position so they can be resolved after a restart. Places of programs that have not been open for 90 days are dropped from the automatic layout (layouts saved under a name keep everything). The diagnostic log is rotated at 300 KB, keeping the previous one as `linde.log.1`. The date of the last update check is kept in `actualizaciones.txt` and a downloaded installer lives in the system temporary folder until it runs. The app works locally. Rules contain window titles, executable paths or app identifiers, and desktop identifiers. The diagnostic log can contain window titles and monitor coordinates. Review excerpts before sharing them. After using the portable edition, its data folder travels with your copy. To transfer your rules between editions, exit the resident, back up the destination file, then copy `anclajes.xml` to the destination rules folder.

## Build and test

On 64-bit Windows, run these commands from the repository root in PowerShell. Use an interactive Windows 11 session for the window tests, and stop other layout managers (PersistentWindows, FancyZones) meanwhile: they move the test windows and the position checks fail at random. The test script stops a running Linde resident by itself and starts it again when it ends, because placing windows as they open would move the test windows too.

```powershell
.\linde\build.ps1
.\linde\pruebas.ps1
.\package.ps1
```

`.\linde\pruebas-vm.ps1` checks display sleep and wake with the real executable inside a throwaway Windows VM; its header says how to run it.

In a disposable interactive session, run `.\linde\pruebas.ps1 -Escritorios` to test desktop switching and window order. This option creates temporary desktops and switches between them. The default tests leave the active desktop in place.

The build script uses the .NET Framework C# compiler included with Windows. Packaging also requires Inno Setup with x64 OS architecture support. Use `-InnoSetupCompiler` to pass the path to `ISCC.exe` if it is outside the standard locations. Both distributables are written to `dist\`.

To publish a version, push a tag such as `v1.4.0`. The release workflow runs `package.ps1`, refuses the tag if it does not match the version compiled into the resident, writes `dist\update.json` (version, file, SHA-256 and size) and creates the GitHub release with the setup, the portable ZIP and that manifest. In-app updates read exactly those files.

For scripting, `linde.exe --panel` opens the panel, `--bandeja` starts the resident quietly, and `--salir` closes the resident. With the resident running, `--guardar [name]` saves the layout (under a name if given), `--restaurar [name]` restores it without the preview, and `--pausar` and `--reanudar` do what the tray menu does. The exit code is 0 when the order is accepted, 1 when that layout does not exist or the name is not usable, and 2 when Linde is not running (`Start-Process linde.exe -ArgumentList '--restaurar','trabajo' -Wait -PassThru` shows it in PowerShell). Run `linde-pin.exe --estado "window title"` to query a window by title. Exit code 10 means pinned and 11 means unpinned.

## License

Linde is free software under the [GNU General Public License v3.0](LICENSE).
