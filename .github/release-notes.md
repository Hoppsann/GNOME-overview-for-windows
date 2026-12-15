## What's new in 1.13.2
- **Fixed for real: search found no apps on some PCs** (since 1.10). Windows keeps old, locked folder links in the Start Menu in some languages (on Norwegian Windows: *Start Menu\Programmer*). Reading the Start Menu stopped with "access denied" at that link, and that error threw away the whole app list, so search only showed Settings, files and web search. Now locked folders and links are skipped, and a problem reading the Start Menu can never cost the app list again.
- Also fixed: *Open file location* could fail for the same reason.

## Download
- **`Overview-Setup.exe`**: the installer. Choose *Start with Windows*, *Check for updates automatically* and *Desktop shortcut*. Installs for your user only, no admin needed. If you already have Overview installed with updates on, it will offer this version by itself.
- **`Overview-standalone.exe`**: the same app without installing. Run it from anywhere. It never checks for updates.

Windows SmartScreen may warn because the exe isn't code-signed yet: click **More info → Run anyway**.
