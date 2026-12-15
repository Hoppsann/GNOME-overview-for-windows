## What's new in 1.13.1
- **Fixed: search could find no apps at all**, only Settings, files and web search. Since 1.10 the app list was only made available after Control Panel had been read too, and reading Control Panel loads other companies' panels (graphics and sound drivers); if one of them hung, the app list never arrived. Now:
  - the apps are available the moment they're read, before anything else,
  - Control Panel and drives are read separately, each with a time limit, and skipped if they hang,
  - reading the app list itself has a time limit too, with the Start Menu shortcuts standing in,
  - the app list is saved, so search has all your apps from the first second after signing in.

## Download
- **`Overview-Setup.exe`**: the installer. Choose *Start with Windows*, *Check for updates automatically* and *Desktop shortcut*. Installs for your user only, no admin needed. If you already have Overview installed with updates on, it will offer this version by itself.
- **`Overview-standalone.exe`**: the same app without installing. Run it from anywhere. It never checks for updates.

Windows SmartScreen may warn because the exe isn't code-signed yet: click **More info → Run anyway**.
