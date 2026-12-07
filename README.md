<p align="center">
  <img src="docs/banner.png" alt="Overview: GNOME-style Activities overview for Windows" width="100%">
</p>

<p align="center">
  <a href="https://github.com/Hoppsann/GNOME-overview-for-windows/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/Hoppsann/GNOME-overview-for-windows?label=download&color=3584e4"></a>
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8-512bd4">
</p>

**Overview** brings GNOME's Activities overview to Windows. Tap the Windows key and every open window
zooms out into a live grid with a search bar on top. Find a window, launch an app or search the web,
then tap the Windows key again to jump straight there.

<p align="center">
  <img src="docs/screenshots/overview.png" alt="The overview: every open window as a live thumbnail, with a search bar on top" width="90%">
</p>

## Features

- **One key.** A lone tap of the Windows key opens the overview. Win+E, Win+Shift+S and every other
  Windows shortcut keep working.
- **Live windows.** Thumbnails are live, not screenshots. Videos keep playing and chats keep scrolling.
- **Alt+Tab, but better.** The window you used before the current one is highlighted when the overview
  opens, so a **double-tap** of the Windows key flips between your last two windows.
- **Search everything Start finds.** Typing filters your open windows and shows matching installed apps
  (desktop and Microsoft Store), Windows Tools (Services, Event Viewer…), Settings pages
  (`wallpaper`, `bluetooth`), Control Panel items and tasks (`environment variables`), and files and
  folders from the Windows Search index and your recent files, in a row of their own. Apps are found by
  their exe name too (`cmd`, `regedit`), and Run-dialog commands and paths work (`winver`,
  `services.msc`, `%appdata%`, `C:\Users`). Fuzzy matching works: `vsc` finds Visual Studio Code.
- **More from search.** Your user folders, drives (`c:`), This PC and Recycle Bin; text inside your
  documents; arithmetic (`12*7,5` shows the answer, Enter copies it); website addresses (`vg.no` opens
  the site); and *Shut down*, *Restart*, *Sleep*, *Lock*, *Sign out* and *Switch user* (the first three
  ask before they act).
- **Filters, like Start's.** Start with `apps:`, `settings:`, `docs:`, `folders:`, `photos:`,
  `music:`, `videos:` or `web:` to search only that. A file filter alone (`photos:`) shows the newest.
- **Learns what you use.** Results you picked before for the same letters come first (the latest pick
  wins), and apps you use a lot rank higher. If you open Command Prompt after typing `c`, then `c`
  alone brings it up next time.
- **Web search.** If nothing on your PC matches, press Enter to search in your default browser with
  its own search engine. Suggestions appear while you type.
- **App grid.** The ⋮⋮⋮ button at the end of the search bar shows every installed app.
- **Right-click menus.** Run as administrator, open file location, properties, new window, end task.
- **Keyboard first, mouse friendly.** Arrows, Tab and the scroll wheel move the selection, and clicks
  work as you'd expect.
- **Stays out of the way.** The taskbar stays visible, and the Start button still opens Start.

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/search.png" alt="Searching: matching apps, web suggestions and windows"></td>
    <td width="50%"><img src="docs/screenshots/app-grid.png" alt="The app grid with every installed app"></td>
  </tr>
  <tr>
    <td align="center"><b>Search</b>: apps, windows and web suggestions</td>
    <td align="center"><b>App grid</b>: everything you have installed</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/screenshots/context-menu.png" alt="Right-click menu on an app with Run as administrator"></td>
    <td width="50%"><img src="docs/screenshots/window-menu.png" alt="Right-click menu on an open window"></td>
  </tr>
  <tr>
    <td align="center"><b>Right-click an app</b>: run as admin and more</td>
    <td align="center"><b>Right-click a window</b>: new window, close, end task</td>
  </tr>
</table>

## Install

1. Download **`Overview-Setup.exe`** from the [latest release](https://github.com/Hoppsann/GNOME-overview-for-windows/releases/latest).
2. Run it and choose:
   - **Start with Windows**
   - **Check for updates automatically**
   - **Desktop shortcut**
3. Tap the Windows key.

Setup installs for your user only (no admin needed) and adds Overview to the Start menu and to
**Settings → Apps → Installed apps**, where you can uninstall it like any other app.

Prefer not to install? Download **`Overview-standalone.exe`** and run it from anywhere. It never
checks for updates.

> [!NOTE]
> The exe isn't code-signed yet, so Windows SmartScreen may warn the first time.
> Click **More info → Run anyway**.

## Updates

If you ticked **Check for updates** during setup, Overview checks this repo's
[Releases](https://github.com/Hoppsann/GNOME-overview-for-windows/releases) when it starts and twice a
day after that. When a new version is out, it asks first. Say yes and it downloads, installs and
restarts in a few seconds, keeping your settings. You can also check by hand, or switch automatic
checks on or off, from the tray menu.

## How to use

| Do this | To |
| --- | --- |
| Tap **Windows** | Open the overview |
| Tap **Windows** again | Switch to the highlighted window |
| **Double-tap Windows** | Jump back to your previous window |
| Type | Search windows, apps and the web |
| **Enter** | Open the selected window, app or search |
| **Arrows / Tab / scroll wheel** | Move the selection (Tab goes left to right, row by row) |
| **Esc** | Clear the search, then close without switching |
| **Backspace** (empty search) | Close the selected window (the app can still ask to save) |
| **Del** (empty search) | Force-close the selected app |
| **Right-click** or **Menu key** | More actions for the selected window or app |
| Middle-click or **×** | Close a window |

## Settings

Open **Settings** from the tray icon's menu, from the **Overview Settings** shortcut in the Start menu,
or with `Overview.exe --settings`. Changes apply right away.

| Section | Options |
| --- | --- |
| General | Windows key opens Overview; a second tap switches to the highlighted window or just closes; top-left hot corner; start with Windows; automatic updates |
| Search | Web search suggestions; web search engine (your browser's default, Google, Bing, DuckDuckGo or Brave Search); search files and folders; rank results by what you use, with a button to clear that history; how many app results to show |
| Appearance | Animation speed (normal, fast, slow or off); how much the background is darkened |

## Privacy

Overview runs entirely on your PC. It only goes online for two things, and you can turn both off:

- **Web search suggestions.** While suggestions are on, what you type is sent to your browser's search
  engine (Google, Bing or Brave), the same as typing in the browser's address bar. Turn this off in the tray menu.
- **Update checks**, if you chose them during setup. These only contact GitHub.

File search reads the Windows Search index on your PC, the same one Start uses; nothing leaves your PC. To rank apps the way Start does, search also reads the launch counts Windows keeps for Start, the taskbar and the desktop (the UserAssist registry key), locally and read-only. Turning off *Rank results by what you use* in Settings stops that too.

Settings, a small log and what search has learned (`usage.json`) are stored in `%APPDATA%\Overview`.
Delete `usage.json` to make search forget.
"Start with Windows" uses a Task Scheduler task that runs at sign-in (it starts sooner than the
Startup list), or the Startup list if the task can't be created. The exe unpacks itself once to
`%TEMP%\.net\Overview` so later starts are faster.

## Known limitations

- Windows hides key presses from normal apps while an **admin window** has focus, so the Windows key
  opens Start there instead.
- **Minimized windows** show their last frame, because Windows doesn't let them draw.
- With taskbar **auto-hide** on, the taskbar stays hidden until you point at the bottom of the screen,
  same as always. Windows 11 doesn't let apps show it on their own. The overview keeps that strip free,
  so the taskbar slides up on top of it.
- The overview opens on the monitor your mouse is on.

## Build from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). In PowerShell:

```powershell
git clone https://github.com/Hoppsann/GNOME-overview-for-windows.git
cd GNOME-overview-for-windows
./build.ps1
```

This creates `dist/Overview-Setup.exe` and `dist/Overview-standalone.exe`. They are the same
program: when the file name contains "Setup", it runs as the installer.

Releases are automatic: when the `<Version>` in `src/Overview/Overview.csproj` changes on `main`,
the [Release workflow](.github/workflows/release.yml) builds both exes on Windows and publishes them
as a GitHub Release, using `.github/release-notes.md` as the description. Installed copies with
updates turned on pick it up from there.

<details>
<summary><b>How it works</b></summary>

| File | What it does |
| --- | --- |
| `KeyboardHook.cs` | Low-level keyboard hook that detects a lone Windows-key tap and masks it so Start doesn't open |
| `WindowEnumerator.cs` | Lists Alt+Tab-style windows with app names and icons |
| `OverviewWindow.cs` | The overview itself: DWM live thumbnails, animation, search, keyboard and mouse |
| `Layout.cs` | GNOME-like row packing that keeps windows' relative sizes |
| `AppCatalog.cs` | All installed apps from `shell:AppsFolder` (desktop and Store) |
| `Search.cs` | Fuzzy matching: prefix, word start, acronym, substring |
| `SearchSources.cs` | Settings pages, Control Panel, Run commands and paths, files (Windows Search index + recent files) |
| `Usage.cs` | Learns from what you pick and use, to rank search results |
| `WebSearch.cs` / `WebSuggest.cs` | Default-browser web search and search suggestions |
| `ShellActions.cs` | Right-click actions: run as admin, file location, properties |
| `Launcher.cs` | Starts apps, folders and searches on a separate thread so the overview never freezes |
| `Unelevated.cs` | If Overview runs as administrator, has Explorer start things, so they don't run as administrator too |
| `Mru.cs` | Most-recently-used window order for the Alt+Tab-style switching |
| `HotCorner.cs` | Optional top-left hot corner |
| `Installer.cs` / `SetupWindow.cs` | Setup wizard, install, update and uninstall |
| `SettingsWindow.cs` | The Settings window |
| `Updater.cs` | Checks GitHub Releases and downloads new versions |

</details>
