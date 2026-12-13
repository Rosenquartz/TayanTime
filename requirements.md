# TayanTime: Requirements

**App name: TayanTime.** Internal app for the owner and friends. A Korean-style "you've been on the computer a while" time notice that pops up over everything, games included. Security and robustness are low priority; simplicity is the top priority.

## Purpose
Show a popup on screen at scheduled times with a configurable message and the current time, for example:

```
과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.
현재 시각은 11:00 PM입니다.
잠시 휴식을 취하세요.
```

English equivalent: "Excessive computer use can interfere with normal daily life. The current time is 11:00 PM. Take a short break."

## Decisions

| Topic | Decision |
|---|---|
| Platform | Windows 10 and 11 only |
| Stack | C# + WinForms on .NET Framework 4.8 (built into Win 10/11, so tiny EXE, no runtime install) |
| Look | Plain native Windows 10/11 dialogs and default controls; no custom theming or animation |
| Distribution | One `TayanTimeSetup.exe` (contains the app). Real install with admin rights (UAC prompt) into `C:\Program Files\TayanTime` |
| Install extras | Start Menu shortcut, optional Desktop shortcut, entry in Windows "Installed apps" with an uninstaller |
| Schedule | An explicit editable list of times of day, same list every day |
| Default schedule (baked into the EXE) | Hourly from 6:00 pm to 9:00 pm, then every 30 minutes from 9:00 pm to 2:00 am (14 times: 6, 7, 8, 9, 9:30, 10 ... 1:30, 2:00) |
| Midnight | Times after midnight (e.g. 12:00 am, 1:30 am) are just entries in the daily list; no day-of-week logic |
| Missed reminders | Skipped. If the PC is off or asleep at the scheduled time, nothing is shown later |
| Time format | 12-hour, e.g. "11:00 PM" |
| Message | One editable template with a `{time}` placeholder. Korean (Unicode) text supported |
| Default message | Korean, three lines (see below). `{time}` is the 12-hour time, e.g. "11:00 PM" |
| Movie Mode | On by default, configurable. While VLC is fullscreen on the primary monitor, a due reminder is skipped (not deferred, no chime). VLC on another monitor, windowed or maximized VLC, and browser fullscreen do not count |
| Popup look | Text only, no background: bold white text with a thin dark outline. The time is larger (18 pt vs 15 pt) and shown as e.g. "11:00 PM" |
| Popup position | Centered on the monitor of the active window (the game's), always on top, re-asserted while shown |
| Popup duration | Stays up for 60 seconds, then closes itself. The settings window's Test popup lasts 5 seconds |
| Dismissal | None, by design. No button, no click-to-close. The popup is click-through, so clicks reach the game or app underneath |
| Sound | Chime on popup, using a built-in Windows system sound (no audio files) |
| Startup | "Run at Windows startup" checkbox, **on by default**: turned on at the first run for each user (no settings file yet). At login it starts hidden in the tray |
| Settings | Each user edits their own copy; saved in a plain text file at `%AppData%\TayanTime\settings.txt` (Program Files is not writable without admin); defaults are baked into the EXE |

## Default message
Stored as `과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.\n현재 시각은 {time}입니다.\n잠시 휴식을 취하세요.`

Based on the Korean game notice, adapted to computer use in general:
- "게임 이용" (gaming) became "컴퓨터 사용" (computer use), and the League of Legends mention was removed.
- The original second sentence ("N hours have passed since playing") needs play-time tracking, which is out of scope, so it is replaced by the current time.
- A third line, "Take a short break", was added.

## Functional requirements
- **F1.** Run in the background and show the popup at each scheduled time.
- **F2.** A single settings window (no pages; Save confirms with a "Settings saved." notification) edits the time list (multi-select remove; +30 / +1:00 buttons step the time picker), message template, "Run at Windows startup" and Movie Mode, with Save and Cancel. The times and the message each have a Reset to default button that restores the baked-in values. A Test popup button shows a 5-second popup.
- **F3.** Tray icon with Settings... (opens the settings window) and Exit. The settings window opens on every manual launch; closing it hides it to the tray and the app keeps running.
- **F4.** Popup is a topmost window and does not steal keyboard focus, so it will not interrupt typing or game input. It cannot be dismissed and is click-through.
- **F5.** Popup shows the template with `{time}` replaced by the current local time, in 12-hour format.
- **F6.** Only one instance runs at a time. Launching it again (e.g. from the Start Menu) opens the settings window in the running instance.
- **F7.** If no settings file exists, the baked-in defaults are used and the file is created on first Save.
- **F8.** Movie Mode checkbox in the settings window (see Decisions). The Test popup ignores Movie Mode.

## Non-functional requirements
- TayanTimeSetup.exe is the only file shared with friends, under a few MB.
- The app itself runs without admin rights; only Setup and Uninstall need them.
- Low CPU use while idle.
- Plain, readable code; a few files; no third-party libraries.

## Out of scope for v1
- Overlay on exclusive-fullscreen games. A topmost window shows over windowed and borderless games only. Exclusive fullscreen would need graphics hooking, which is complex and may trigger anti-cheat.
- Multiple messages, per-day schedules, custom sounds, interval-based schedules, snooze.
- Auto-update, custom install folder, any network access.
