using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace TayanTime
{
    // Baked-in defaults.
    static class Defaults
    {
        public static readonly string[] Times = new string[]
        {
            "18:00", "19:00", "20:00", "21:00", "21:30", "22:00", "22:30",
            "23:00", "23:30", "00:00", "00:30", "01:00", "01:30", "02:00"
        };

        public const string Message =
            "과도한 컴퓨터 사용은 정상적인 일상 생활에 지장을 줄 수 있습니다.\n" +
            "현재 시각은 {time}입니다.\n" +
            "잠시 휴식을 취하세요.";

        public const bool MovieMode = true;
        public const bool RunAtStartup = true;   // applied on first run (see TrayApp)
    }

    // The user's settings, stored in %AppData%\TayanTime\settings.txt:
    //
    //   times=18:00,19:00,...
    //   message=first line\nsecond line
    //   moviemode=1
    //
    // "\n" in the file stands for a line break in the message.
    class Settings
    {
        public List<string> Times;   // "HH:mm", 24-hour
        public string Message;
        public bool MovieMode;       // skip reminders while VLC is fullscreen on the primary monitor

        public static string FolderPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TayanTime");
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(FolderPath, "settings.txt"); }
        }

        public static bool FileExists
        {
            get { return File.Exists(FilePath); }
        }

        // "Run at Windows startup": a value in the current user's Run key, holding the
        // quoted EXE path plus --tray. Current-user key, so no admin rights needed.
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "TayanTime";

        // True when this EXE runs from C:\Program Files\TayanTime (installed by Setup).
        public static bool IsInstalledCopy
        {
            get
            {
                string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "TayanTime");
                return string.Equals(Path.GetFullPath(exeDir).TrimEnd('\\'),
                    Path.GetFullPath(installDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static bool StartupEnabled
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (value)
                    {
                        string exe = Assembly.GetExecutingAssembly().Location;
                        key.SetValue(RunValueName, "\"" + exe + "\" --tray");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
        }

        public static Settings CreateDefault()
        {
            Settings s = new Settings();
            s.Times = new List<string>(Defaults.Times);
            s.Message = Defaults.Message;
            s.MovieMode = Defaults.MovieMode;
            return s;
        }

        // Reads the settings file. Anything missing or unreadable falls back to the
        // defaults; no error dialogs.
        public static Settings Load()
        {
            Settings s = CreateDefault();
            if (!FileExists)
            {
                return s;
            }
            try
            {
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq < 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1);
                    if (key == "times")
                    {
                        List<string> times = ParseTimes(value);
                        if (times != null)
                        {
                            s.Times = times;
                        }
                    }
                    else if (key == "message")
                    {
                        s.Message = value.Replace("\\n", "\n");
                    }
                    else if (key == "moviemode")
                    {
                        s.MovieMode = value.Trim() != "0";
                    }
                }
            }
            catch (Exception)
            {
                return CreateDefault();
            }
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(FolderPath);
            string[] lines = new string[]
            {
                "times=" + string.Join(",", Times.ToArray()),
                "message=" + Message.Replace("\r", "").Replace("\n", "\\n"),
                "moviemode=" + (MovieMode ? "1" : "0")
            };
            File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
        }

        // "18:00, 19:30" -> list. An empty value is a valid empty list.
        // Returns null if any entry is not a valid HH:mm time.
        private static List<string> ParseTimes(string value)
        {
            List<string> times = new List<string>();
            foreach (string part in value.Split(','))
            {
                string t = part.Trim();
                if (t.Length == 0)
                {
                    continue;
                }
                DateTime parsed;
                if (!DateTime.TryParseExact(t, "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                {
                    return null;
                }
                string normalized = parsed.ToString("HH:mm", CultureInfo.InvariantCulture);
                if (!times.Contains(normalized))
                {
                    times.Add(normalized);
                }
            }
            return times;
        }
    }
}
