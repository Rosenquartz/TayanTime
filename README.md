# TayanTime

A small Windows reminder app inspired by the gaming-time notices in Korea. At set times it shows a short message and the current time in the middle of the screen, on top of everything, games included.

> **To install, just run `TayanTimeSetup.exe`.** That's all you need.

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-blue)

## What it does

- Shows a text-only popup (white, outlined) at each reminder time, with a system chime.
- The popup stays for 60 seconds. You can't click it, and it never steals focus from your game.
- Default schedule: hourly from 6 PM to 9 PM, then every 30 minutes until 2 AM.
- The default message is in Korean. An English version is in [messages.txt](messages.txt).
- **Movie Mode** (on by default) skips a reminder while VLC is fullscreen on the main monitor. Skipped reminders aren't shown later.
- Runs in the system tray and starts with Windows.

## Install

1. Run `TayanTimeSetup.exe` and accept the admin prompt.
2. Choose whether you want a desktop shortcut, then click **Install**.

The app installs to `C:\Program Files\TayanTime` and adds itself to the Start Menu and to **Settings → Apps → Installed apps**. To update, run a newer Setup; it replaces the old version and keeps your settings.

## Use

Open **TayanTime** from the Start Menu, or double-click the tray icon, to get the settings window:

- **Reminder times:** pick a time, then click **Add**. **+30** and **+1:00** move the picker forward. You can select several times and **Remove** them together.
- **Message:** `{time}` is replaced with the current time, e.g. `11:00 PM`. **Test popup** shows it for 5 seconds.
- **Run at startup** and **Movie Mode** checkboxes.
- **Reset to default** buttons for the times and the message.

Click **Save**; a "Settings saved." notification confirms it. To quit, right-click the tray icon and choose **Exit**.

Settings are stored in `%AppData%\TayanTime\settings.txt`.

## Uninstall

Go to **Settings → Apps → Installed apps → TayanTime → Uninstall**. It asks whether to also delete your settings.

## Limitations

- The popup can't appear over games in exclusive fullscreen. Borderless or windowed fullscreen works.
- Only one message template at a time.

## For developers

Run `build.bat` to build `TayanTimeSetup.exe` from source. It needs nothing beyond Windows.

### Project layout

| Path | Contents |
|---|---|
| `src/` | The app: tray, scheduler, popup, settings window, Movie Mode |
| `setup/` | The installer and uninstaller |
| `assets/` | The app icon |
| `tools/` | The icon generator script |
| `requirements.md`, `plan.md` | Design notes |
| `messages.txt` | Message templates to copy and paste |
