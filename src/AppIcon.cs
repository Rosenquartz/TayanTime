using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace TayanTime
{
    // The "T" icon (assets\TayanTime.ico), embedded in the EXE by build.bat.
    static class AppIcon
    {
        // All sizes; windows pick what they need.
        public static Icon Full()
        {
            return Load(Size.Empty);
        }

        // The small size, for the tray.
        public static Icon Small()
        {
            return Load(SystemInformation.SmallIconSize);
        }

        private static Icon Load(Size size)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("TayanTime.ico"))
            {
                if (s == null)
                {
                    return SystemIcons.Information;   // built without the icon
                }
                return size.IsEmpty ? new Icon(s) : new Icon(s, size);
            }
        }
    }
}
