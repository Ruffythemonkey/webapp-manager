using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.UI.Shell;

namespace FoxyWebAppManager.Helpers
{
    public enum TaskbarPinResult
    {
        Pinned,
        Declined,
        Unavailable
    }

    /// <summary>
    /// Pins a Web-App with the official TaskbarManager, Windows asks the user for confirmation.
    /// The API only pins the "current app", which is identified by the AppUserModelID of the process.
    /// Firefox pins its own Web-Apps the same way: it changes the id for a moment.
    /// Available for desktop apps since Windows 11 build 26100.7705 / 26200.7705.
    /// </summary>
    internal static class TaskbarPinHelper
    {
        private const string OwnAppId = "FoxyWebAppManager";
        private static readonly TimeSpan StartMenuTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan RestoreDelay = TimeSpan.FromMilliseconds(100);

        //nobody answers the Windows dialog faster, so it was not shown
        private static readonly TimeSpan MinimumAnswerTime = TimeSpan.FromMilliseconds(500);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        [DllImport("shell32.dll")]
        private static extern int GetCurrentProcessExplicitAppUserModelID(out IntPtr appId);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, in Guid riid, out IntPtr item);

        /// <summary>
        /// Must be called on the UI thread while the window is in the foreground
        /// </summary>
        /// <param name="appId">AppUserModelID of the start menu shortcut</param>
        /// <returns></returns>
        public static async Task<TaskbarPinResult> PinAsync(string appId)
        {
            try
            {
                if (!await WaitForStartMenuEntryAsync(appId))
                    return TaskbarPinResult.Unavailable;

                var ownId = GetProcessAppId() ?? OwnAppId;
                var watch = Stopwatch.StartNew();
                Task<bool> request;

                if (SetCurrentProcessExplicitAppUserModelID(appId) != 0)
                    return TaskbarPinResult.Unavailable;

                try
                {
                    request = TaskbarManager.GetDefault().RequestPinCurrentAppAsync().AsTask();
                    await Task.Delay(RestoreDelay);
                }
                finally
                {
                    _ = SetCurrentProcessExplicitAppUserModelID(ownId);
                }

                if (await request)
                    return TaskbarPinResult.Pinned;

                return watch.Elapsed < MinimumAnswerTime
                    ? TaskbarPinResult.Unavailable
                    : TaskbarPinResult.Declined;
            }
            catch (Exception)
            {
                return TaskbarPinResult.Unavailable;
            }
        }

        /// <summary>
        /// A new shortcut appears in shell:AppsFolder with a delay
        /// </summary>
        private static async Task<bool> WaitForStartMenuEntryAsync(string appId)
        {
            var watch = Stopwatch.StartNew();
            while (!IsInStartMenu(appId))
            {
                if (watch.Elapsed > StartMenuTimeout)
                    return false;

                await Task.Delay(250);
            }
            return true;
        }

        private static bool IsInStartMenu(string appId)
        {
            var shellItem = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
            if (SHCreateItemFromParsingName($@"shell:AppsFolder\{appId}", IntPtr.Zero, shellItem, out var item) != 0)
                return false;

            Marshal.Release(item);
            return true;
        }

        private static string? GetProcessAppId()
        {
            if (GetCurrentProcessExplicitAppUserModelID(out var pointer) != 0)
                return null;

            try
            {
                return Marshal.PtrToStringUni(pointer);
            }
            finally
            {
                Marshal.FreeCoTaskMem(pointer);
            }
        }
    }
}
