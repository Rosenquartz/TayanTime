# TayanTime: Implementation Plan

See `requirements.md` for what and why. This file covers how.

## Stack
- C# 5, WinForms, .NET Framework 4.8 (ships with Windows 10 and 11).
- **C# 5 only:** the Windows-bundled `csc.exe` does not understand newer syntax. No `=>` expression bodies, no `$"..."` interpolation, no `?.`, no `nameof`, no `dynamic` (it would need `Microsoft.CSharp.dll`).
- `Application.EnableVisualStyles()` is called, so controls use the native Windows 10/11 look.
- Build with the `csc.exe` that ships in `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\`. No Visual Studio or SDK is needed.
- Output: `TayanTime.exe` (the app) and `TayanTimeSetup.exe` (installer with `TayanTime.exe` embedded), both small.

## Project layout
```
tayantime/
  requirements.md
  plan.md
  build.bat          compiles src\*.cs into TayanTime.exe
  src/
    Program.cs       entry point, single-instance mutex, starts tray
    Settings.cs      Defaults, load and save of settings.txt, startup registry toggle
    Scheduler.cs     timer that decides when to fire
    MovieMode.cs     detects VLC fullscreen on the primary monitor
    PopupForm.cs     the centered reminder popup
    SettingsForm.cs  the settings window (first run, and Settings from the tray)
    TrayApp.cs       NotifyIcon and context menu, owns the other pieces
  setup/
    Setup.cs         installer and uninstaller (separate EXE)
    setup.manifest   requests administrator rights
```

## Components

### Settings.cs
- `Defaults`: times `18:00, 19:00, 20:00, 21:00, 21:30, 22:00, 22:30, 23:00, 23:30, 00:00, 00:30, 01:00, 01:30, 02:00`; message: first line `과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.`, second line `현재 시각은 {time}입니다.`, third line `잠시 휴식을 취하세요.`.
- File: `%AppData%\TayanTime\settings.txt`, UTF-8 so Korean text works. The folder is created on first Save.
  ```
  times=18:00,19:00,20:00,21:00,21:30,22:00,22:30,23:00,23:30,00:00,00:30,01:00,01:30,02:00
  message=과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.\n현재 시각은 {time}입니다.\n잠시 휴식을 취하세요.
  moviemode=1
  ```
  `\n` in the file stands for a newline in the message.
- Load: if the file is missing or a line is bad, fall back to the defaults. No error dialogs.
- Startup is on by default: on the first run for a user (no `settings.txt` yet) the installed copy turns the startup entry on itself. Unticking it and saving turns it off for good.
- Only the installed copy (`C:\Program Files\TayanTime`) sets or repoints the startup entry automatically, and Save only writes it when the checkbox changed. So running or saving from a test copy never changes what starts at sign-in.
- Startup toggle: write or delete the value `TayanTime` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, with the EXE path in quotes plus `--tray`: `"C:\Program Files\TayanTime\TayanTime.exe" --tray`. The quotes matter, because the path contains a space. Current-user key, so no admin rights are needed.

### Scheduler.cs
- A `System.Windows.Forms.Timer` ticks every 5 seconds.
- On each tick, compare the current local `HH:mm` to the time list. If it matches and `HH:mm` differs from `lastFired`, fire the event and set `lastFired`.
- No catch-up logic, because missed reminders are skipped by design. A PC that was off simply never ticks.
- Sleep or resume also needs no special handling: ticks resume and only the current minute is checked.

### MovieMode.cs
- When a reminder is due and Movie Mode is on, look for a visible, non-minimized window belonging to `vlc.exe` that has no title bar and covers the whole primary monitor. If found, skip the reminder entirely: no popup, no chime, not shown later.
- Only VLC, only the primary monitor. VLC fullscreen on another monitor, windowed or maximized VLC (has a title bar), and browser fullscreen still get the popup.
- The Test popup bypasses this check.

### PopupForm.cs
- No box, no title bar, no buttons: only the text is visible. Bold white Malgun Gothic (has Korean characters) at 15 pt with a thin 1.5 px dark outline. The `{time}` part is drawn at 18 pt on the same baseline, followed by a space's width of gap. Lines are centered.
- The text is drawn into a 32-bit bitmap with transparency and handed to Windows with `UpdateLayeredWindow`, so everything outside the letters is fully transparent.
- Look settings (font, sizes, outline) are constants at the top of `PopupForm.cs`.
- `TopMost = true`, `ShowInTaskbar = false`.
- Centered on the monitor that holds the active (foreground) window, i.e. the game's monitor: `Screen.FromHandle(GetForegroundWindow())`, then center within its working area.
- While shown, a 1-second timer re-asserts topmost (`SetWindowPos` with `HWND_TOPMOST`, no activate), because some borderless games push themselves on top.
- Override `ShowWithoutActivation` to return `true` and add `WS_EX_NOACTIVATE` in `CreateParams` so it never steals focus from the game.
- Click-through: add `WS_EX_TRANSPARENT` and `WS_EX_LAYERED` in `CreateParams` so every mouse click passes to the window underneath. The popup is purely visual.
- **Cannot be dismissed.** It closes only when its 60-second timer ends. No click, key or button closes it (by design, matching the Korean notices).
- Exception: the settings window's **Test popup** shows the same popup but closes after 5 seconds. The duration is a constructor parameter (60 or 5).
- On show, play `System.Media.SystemSounds.Exclamation.Play()`.
- Time text: `DateTime.Now.ToString("h:mm tt")` with the invariant culture to give "11:00 PM".
- If a popup is already open when the next one fires, close the old one first so they never stack.

### SettingsForm.cs
- One window with everything on it; no pages. Fixed-size dialog, Malgun Gothic 9 pt.
  - **Reminder times** box (left): list of times shown as "6:00 PM" (Ctrl/Shift+click to select several), a time picker, **+30** and **+1:00** (step the picker forward; they don't add anything), Add, Remove (removes every selected time), and **Reset to default** (asks for confirmation). Adding a time already in the list just selects it. An empty list is allowed and means no reminders. The list is sorted starting from 6:00 AM, so after-midnight times appear last.
  - **Message** box (right): multiline text box, hint "Use {time} where the current time should appear", a live preview with the time filled in, **Test popup** (5-second popup), and **Reset to default** (asks for confirmation).
  - Below: "Run at Windows startup" and "Movie Mode: skip reminders while VLC is fullscreen on the main monitor" (on by default) checkboxes.
  - **Save** and **Cancel** buttons.
- Save writes `settings.txt`, applies the startup toggle, reloads the scheduler, then hides the window to the tray and shows a Windows notification from the tray icon: "TayanTime: Settings saved."
- Cancel, Esc or the close button discard changes and hide the window. First run: Cancel still starts the app with the defaults.
- If the window is already open when it is requested again, it is brought to the front with edits kept.

### TrayApp.cs and Program.cs
- `Program.Main` takes a named `Mutex`. If another instance already holds it, the new one sets a named `EventWaitHandle` (`TayanTime.ShowSettings`) and exits; the running instance waits on that event and opens the settings window. So launching from the Start Menu while the app is in the tray opens the settings window instead of doing nothing.
- Starts `TrayApp` (an `ApplicationContext`), which owns the `NotifyIcon`, Scheduler and forms.
- Tray menu: Settings..., Exit. Double-click opens the settings window.
- Launch options: none = open the settings window; `--tray` = start hidden (startup entry); `--popup N` = show an N-second popup at launch, for testing (e.g. over a game).
- Every manual launch opens the settings window (prefilled from settings, or the defaults on first run), so a Start Menu click always shows something. `--tray` (the startup entry) always stays hidden.
- The tray icon uses the built-in `SystemIcons.Information`, so no icon asset is needed.

## Installer (setup/Setup.cs)
- A separate WinForms EXE with `setup.manifest` set to `requireAdministrator`, so Windows shows the UAC prompt on launch.
- `TayanTime.exe` is embedded as a resource (`/resource` flag at compile time).
- **Install mode** (default), a small wizard: Welcome, Options (Desktop shortcut checkbox), Installing, Finish (Launch TayanTime now checkbox).
  1. Stop any running `TayanTime.exe` so it can be overwritten.
  2. Extract it to `C:\Program Files\TayanTime\TayanTime.exe`.
  3. Copy TayanTimeSetup.exe itself to `C:\Program Files\TayanTime\Uninstall.exe`.
  4. Create the Start Menu shortcut (all users), and the Desktop one if ticked.
  5. Write the uninstall entry at `HKLM\Software\Microsoft\Windows\CurrentVersion\Uninstall\TayanTime` (DisplayName, DisplayIcon, InstallLocation, UninstallString pointing at `Uninstall.exe /uninstall`).
  6. If "Launch TayanTime now" is ticked, start it through `explorer.exe "<path>"`. Setup runs as admin, and anything it starts directly would too, possibly as a different account than the friend's own; going through Explorer starts it as the signed-in user.
- **Uninstall mode** (`/uninstall`): stop the app, remove the startup entry for the current user, the shortcuts, the uninstall key and the install folder. It asks whether to also delete `%AppData%\TayanTime` (the settings).
  - A running EXE cannot delete itself, so as its last step the uninstaller starts `cmd /c timeout /t 2 & rmdir /s /q "C:\Program Files\TayanTime"` hidden, then exits.
  - Only the current user's startup entry and settings are removed. Other Windows accounts keep a dead startup entry, which Windows ignores.
- Shortcuts are created with `WScript.Shell` through COM late binding via `Type.InvokeMember` (not `dynamic`), so no extra libraries are needed.
- Startup is not set by the installer. The app turns it on for each user at their first run (a `HKCU` entry), and they can untick it in the settings window, so the installed app never needs admin rights to change settings.

## Build and run
`build.bat`, in two steps:
```
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:TayanTime.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\*.cs
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:TayanTimeSetup.exe /win32manifest:setup\setup.manifest /resource:TayanTime.exe,TayanTime.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll setup\Setup.cs
```
Share only `TayanTimeSetup.exe` (zipped). Friends run it, accept the UAC prompt, and click through the installer.

## Milestones
1. **Skeleton.** `build.bat`, Program, TrayApp with a tray icon and Exit. Confirm it builds and runs.
2. **Popup.** PopupForm with the time substitution, chime, 60-second close, click-through, no dismissal. Wire a temporary hotkey or the Test button.
3. **Scheduler and settings file.** Defaults, load and save, the timer firing. Verify by temporarily setting a time one minute ahead.
4. **Settings window.** One screen: time list editing, message with preview, Test popup, startup and Movie Mode checkboxes, Save and Cancel.
5. **Installer.** Setup.cs with install and uninstall modes, manifest, embedded resource, shortcuts and uninstall entry. Test install, reinstall over a running copy, and uninstall.
6. **Startup.** Registry toggle and `--tray` launch. Verify across a sign-out and sign-in.
7. **Game check.** Test over a windowed game, a borderless game, and exclusive fullscreen (expected to fail, to confirm the limitation).

## Test checklist
- Popup appears centered, on top, and does not take keyboard focus.
- Clicking on the popup does nothing to it, and the click reaches the window or game underneath.
- Chime plays once per popup.
- Popup disappears after exactly 60 seconds and cannot be closed earlier. The Test popup disappears after 5 seconds.
- The same minute never fires twice.
- Korean text in the message survives save and load, and shows correctly.
- 12:00 am (`00:00`) fires and shows "12:00 AM".
- A second launch exits and makes the running copy open the settings window.
- With two monitors, the popup appears on the monitor of the active window.
- The popup stays on top of a borderless game that tries to cover it.
- Deleting `settings.txt` restores the defaults on next launch.
- Cancel discards edits; Save keeps them; reopening shows the saved values.
- Reset to default on the Times page restores the 14 default times; on the Message page it restores the default Korean message. Neither touches the other page, and nothing is saved until Save.
- Times show in order 6:00 pm ... 11:30 pm, 12:00 am ... 2:00 am.
- Movie Mode on: a due reminder is skipped while VLC is fullscreen on the primary monitor; it still shows with VLC windowed, maximized, or fullscreen on another monitor. Movie Mode off: it always shows.
- The startup checkbox adds and removes the Run key, and the value is the quoted path plus `--tray`.
- Adding a duplicate time does nothing; Finish with an empty list works and no popups appear.
- Setup shows the UAC prompt, installs to Program Files, and the app appears in Start Menu and Installed apps.
- Reinstalling while the app is running works. Uninstall leaves no files, folder, shortcuts or registry entries (except settings, if kept).
- "Launch TayanTime now" starts the app as the normal user, not as admin (check in Task Manager, Details, Elevated column).

## Risks and notes
- **Korean text in source code:** `build.bat` passes `/codepage:65001` so `csc.exe` reads the `.cs` files as UTF-8; without it the default message is garbled. Popup and settings window text use Malgun Gothic, which has Korean characters and ships with Windows 10 and 11.
- **Exclusive fullscreen games** will hide the popup. Mitigation: ask friends to use borderless-windowed mode. There is no code fix in scope.
- **Unsigned TayanTimeSetup.exe** triggers a SmartScreen warning, possibly antivirus warnings, and "Unknown publisher" on the UAC prompt. Expected for an internal tool.
- **Each Windows user has separate settings** (stored in their own AppData), and the settings window opens on each user's first launch.
