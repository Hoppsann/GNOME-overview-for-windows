## What's new in 1.11.2
- **Apps come first again, like in Start.** Since 1.10, apps shared the results row with hundreds of Settings pages and Control Panel tasks, and a setting whose name *started* with what you typed ("Sound", "Captions") could push out an app that matched on its second word ("Google **Chrome**", "Visual Studio **Code**"). Now results are ranked the way Start ranks them:
  - a match at the start of any word (including "OneDrive" → `drive`, "PowerShell" → `shell`) comes before loose matches,
  - apps come before Settings, Control Panel, places and power,
  - Settings and the like get at most a few places while apps match, and only show when a word starts with what you typed,
  - loose matches (initials like `vsc`, letters in order) only show when nothing matches properly, so `set` no longer brings up Assetto Corsa,
  - the same name is shown once ("Sound" is both a Settings page and a Control Panel item).

## Download
- **`Overview-Setup.exe`**: the installer. Choose *Start with Windows*, *Check for updates automatically* and *Desktop shortcut*. Installs for your user only, no admin needed. If you already have Overview installed with updates on, it will offer this version by itself.
- **`Overview-standalone.exe`**: the same app without installing. Run it from anywhere. It never checks for updates.

Windows SmartScreen may warn because the exe isn't code-signed yet: click **More info → Run anyway**.
