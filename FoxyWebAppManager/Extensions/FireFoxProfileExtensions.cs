using CommunityToolkit.WinUI;
using FoxyWebAppManager.Helpers;
using FoxyWebAppManager.Models;

namespace FoxyWebAppManager.Extensions
{
    public static class FireFoxProfileExtensions
    {
        extension(FireFoxProfile profile)
        {
            /// <summary>
            /// Retrieve all File/Dir Paths from Profile
            /// </summary>
            /// <returns></returns>
            public FireFoxMainFolder GetMainFolder()
                => new(profile.GetFolderPath());

            public string GetFolderPath()
            {
                var _appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                var _standarfolder = Path.Combine(_appdata, "Mozilla/Firefox");

                return profile.IsRelative ? Path.Combine(_standarfolder, profile.Path) : profile.Path;
            }

            /// <summary>
            /// Create Web-App in StartMenu Directory / FireFox Web-Apps
            /// </summary>
            /// <param name="url"></param>
            /// <param name="firfoxPath"></param>
            /// <param name="iconPath"></param>
            /// <param name="name">Visible name, empty = domain name</param>
            /// <returns>The created or updated Web-App</returns>
            public async Task<TaskbarTab> CreateWebApp(Uri url, string firfoxPath, string iconPath, string? name = null)
            {
                profile.ThrowIfInUse();

                //Todo: Sites can produce 403, bug Telekom.de
                ///Can produce 403 see Methode
               // url = await url.UriMovedCheckup();

                var usedShortcuts = FireFoxIniParser.LoadProfilesFromInstalledFF().GetUsedShortcuts();
                var oldShortcuts = profile.GetMainFolder().GetJson().taskbarTabs
                    .ToDictionary(x => x.id, x => x.GetShortcutPath());

                var setJson = profile
                    .GetMainFolder()
                    .SetJson(url, name, usedShortcuts);

                iconPath = setJson.CopyIcon(iconPath);
                var args = setJson.GetWindowsLnkArguments(url);

                var startmenu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                var destPath = Path.Combine(startmenu, setJson.taskbarTab.shortcutRelativePath!);

                Shortcut.Shortcut.CreateShortcutWithAppId(destPath, firfoxPath, args, iconPath, setJson.taskbarTab.id);

                //the Web-App already existed and got a new name
                if (oldShortcuts.TryGetValue(setJson.taskbarTab.id, out var oldShortcut)
                    && File.Exists(oldShortcut)
                    && !oldShortcut.Equals(destPath, StringComparison.OrdinalIgnoreCase))
                    File.Delete(oldShortcut);

                ShellNotifyHelper.IconChanged(destPath);

                return setJson.taskbarTab;
            }

            /// <summary>
            /// Firefox reads taskbartabs.json only once per session and overwrites it from memory.
            /// A Web-App added meanwhile is unknown to the running Firefox: it creates its own one
            /// with a new id (AppUserModelID), which ends in a second taskbar icon.
            /// </summary>
            public void ThrowIfInUse()
            {
                if (profile.IsProfileInUse())
                    throw new InvalidOperationException(
                        string.Format("FirefoxIsRunning".GetLocalized(), profile.Name));
            }

            /// <summary>
            /// cautions this delete all Profile Files
            /// </summary>
            public void RemoveProfileFolder()
            {
                var dir = profile.GetMainFolder().ProfilePath;

                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }

            /// <summary>
            /// prof is profile in use by parent.lock file is locked
            /// </summary>
            /// <returns></returns>
            public bool IsProfileInUse()
            {
                var lockFile = profile.GetMainFolder().ParentLockFile;

                if (!File.Exists(lockFile))
                {
                    // Lock-Datei fehlt → Profil sehr wahrscheinlich frei
                    return false;
                }

                try
                {
                    // Versuche, die Datei exklusiv zu öffnen
                    // FileShare.None verhindert andere Prozesse auf diese Datei zuzugreifen
                    using var fs = new FileStream(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    // Datei konnte geöffnet werden → Profil ist nicht in Benutzung
                    return false;
                }
                catch (IOException)
                {
                    // Datei gesperrt → Profil wird von Firefox verwendet
                    return true;
                }
                catch (UnauthorizedAccessException)
                {
                    // Zugriff verweigert → konservativ annehmen, dass Profil läuft
                    return true;
                }
                catch
                {
                    // Andere Fehler → sicherheitshalber Profil als aktiv markieren
                    return true;
                }
            }

            /// <summary>
            /// gives the folder of all Profiles
            /// </summary>
            /// <returns></returns>
            public string GetProfileMainDirectory()
                => new DirectoryInfo(profile.GetMainFolder().ProfilePath).Parent!.FullName;
        }

        extension(IEnumerable<FireFoxProfile> profiles)
        {
            /// <summary>
            /// Profiles.ini can contain profiles whose folder was deleted
            /// </summary>
            /// <returns></returns>
            public List<FireFoxProfile> WithExistingFolder()
                => [.. profiles.Where(x => Directory.Exists(x.GetFolderPath()))];

            /// <summary>
            /// Shortcuts of all Web-Apps in all profiles, they share one start menu folder
            /// </summary>
            /// <returns></returns>
            public List<string> GetUsedShortcuts()
            {
                var ret = new List<string>();

                foreach (var item in profiles)
                {
                    try
                    {
                        ret.AddRange(item.GetMainFolder().GetJson().taskbarTabs
                            .Select(x => x.shortcutRelativePath)
                            .OfType<string>());
                    }
                    catch (Exception)
                    {
                        // a missing or damaged profile must not block the others
                    }
                }

                return ret;
            }

            /// <summary>
            /// prof is profiles in use by parent.lock files is locked
            /// </summary>
            /// <returns></returns>
            public Dictionary<FireFoxProfile, bool> IsProfilesInUse()
            {
                var ret = new Dictionary<FireFoxProfile, bool>();
                
                foreach (var item in profiles)
                    ret.TryAdd(item, item.IsProfileInUse());
                
                return ret;
            }
        }

    }
}
