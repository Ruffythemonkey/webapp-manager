using System.Runtime.InteropServices;

namespace FoxyWebAppManager.Helpers
{
    internal static class ShellNotifyHelper
    {
        private const int SHCNE_UPDATEITEM = 0x00002000;
        private const int SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;
        private const uint SHCNF_PATHW = 0x0005;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        /// <summary>
        /// Asks Windows to reload the icon of a shortcut instead of showing the cached one
        /// </summary>
        /// <param name="shortcutPath"></param>
        public static void IconChanged(string? shortcutPath)
        {
            if (string.IsNullOrEmpty(shortcutPath))
                return;

            var path = Marshal.StringToHGlobalUni(shortcutPath);
            try
            {
                SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW, path, IntPtr.Zero);
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            finally
            {
                Marshal.FreeHGlobal(path);
            }
        }
    }
}
