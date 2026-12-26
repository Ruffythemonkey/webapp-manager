using FoxyWebAppManager.Helpers;
using FoxyWebAppManager.Models;
using Microsoft.Windows.Storage.Pickers;
using System.Text.Json;

namespace FoxyWebAppManager.Extensions
{
    public static class TaskBarTabExtensions
    {
        extension(TaskbarTab taskbarTab)
        {
            public Uri GetStartUrl()
                => new(taskbarTab.startUrl);

            /// <summary>
            /// Get Domain Name eg https://google.com => google
            /// </summary>
            /// <returns></returns>
            public string DomainName()
                => taskbarTab.GetStartUrl().GetDomainNameWithoutExtension();

            /// <summary>
            /// Full path of the start menu shortcut, null when Firefox has not created one
            /// </summary>
            /// <returns></returns>
            public string? GetShortcutPath()
                => string.IsNullOrEmpty(taskbarTab.shortcutRelativePath)
                    ? null
                    : Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                        taskbarTab.shortcutRelativePath);

            /// <summary>
            /// Get Web-App Icon From Profile
            /// </summary>
            /// <param name="profile"></param>
            /// <returns></returns>
            public string GetIcon(FireFoxProfile profile)
                => Path.Combine(profile.GetMainFolder().IconFolder, $"{taskbarTab.id}.ico");

            /// <summary>
            /// Sets the visible name and the matching shortcut path, the file itself is not touched
            /// </summary>
            /// <param name="newName"></param>
            /// <param name="usedShortcuts"></param>
            /// <returns>false when there is nothing to rename</returns>
            public bool Rename(string? newName, IReadOnlyCollection<string> usedShortcuts)
            {
                newName = newName?.Trim();
                var fileName = newName?.ToFileName();

                if (string.IsNullOrEmpty(fileName) || newName == taskbarTab.name)
                    return false;

                var current = taskbarTab.shortcutRelativePath;
                var others = usedShortcuts
                    .Where(x => !x.Equals(current, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                var separator = current?.LastIndexOf('\\') ?? -1;

                taskbarTab.name = newName;
                taskbarTab.shortcutRelativePath = separator > 0
                    ? FireFoxMainFolderExtension.GetFreeShortcutPath([fileName], others, current![..separator])
                    : FireFoxMainFolderExtension.GetFreeShortcutPath([fileName], others);

                return true;
            }

            /// <summary>
            /// retrive a new Icon
            /// </summary>
            /// <param name="profile"></param>
            /// <returns></returns>
            public async Task<string> SetIconAsync(FireFoxProfile profile)
            {
                var openPicker = new FileOpenPicker(App.MainWindow.AppWindow.Id);
                openPicker.FileTypeFilter.Add(".ico");
                openPicker.FileTypeFilter.Add(".png");
                openPicker.FileTypeFilter.Add(".jpg");
                openPicker.FileTypeFilter.Add(".jpeg");
                var file = await openPicker.PickSingleFileAsync();
                if (file != null)
                {
                    return file.Path;
                }
                return taskbarTab.GetIcon(profile);
            }

            /// <summary>
            /// Update available Web-App
            /// </summary>
            public void UpdateWebApp(string Icon, FireFoxProfile profile)
            {
                profile.ThrowIfInUse();

                var j = profile.GetMainFolder().GetJson();
                if (j is FireFoxTaskbarJson json)
                {
                    var t = json.taskbarTabs.First(x => x.id == taskbarTab.id);
                    t.startUrl = taskbarTab.startUrl;

                    var oldShortcut = t.GetShortcutPath();
                    if (t.Rename(taskbarTab.name, FireFoxIniParser.LoadProfilesFromInstalledFF().GetUsedShortcuts()))
                    {
                        var newShortcut = t.GetShortcutPath()!;
                        if (File.Exists(oldShortcut) && oldShortcut != newShortcut)
                            File.Move(oldShortcut, newShortcut, true);

                        taskbarTab.shortcutRelativePath = t.shortcutRelativePath;
                    }

                    var outputJsonString = JsonSerializer.Serialize(json);
                    File.WriteAllText(profile.GetMainFolder().JsonFile, outputJsonString);
                }

                if (Icon != taskbarTab.GetIcon(profile))
                {
                    //an .ico is copied as is, converting would drop all sizes except one
                    if (Path.GetExtension(Icon).Equals(".ico", StringComparison.OrdinalIgnoreCase))
                        File.Copy(Icon, taskbarTab.GetIcon(profile), true);
                    else
                        Helpers.ImageToIconConverterHelper.ConvertToIcon(Icon, taskbarTab.GetIcon(profile), 64);

                    ShellNotifyHelper.IconChanged(taskbarTab.GetShortcutPath());
                }

            }

            public void RemoveWebAppIO(FireFoxProfile profile)
            {
                profile.ThrowIfInUse();

                var lnkPath = taskbarTab.GetShortcutPath();

                if (File.Exists(lnkPath))
                {
                    Psi.UnpinTaskbar(lnkPath);
                    File.Delete(lnkPath);
                }

                if (File.Exists(taskbarTab.GetIcon(profile)))
                    File.Delete(taskbarTab.GetIcon(profile));

                var json = profile.GetMainFolder().GetJson();
                json.taskbarTabs.Remove(taskbarTab);
                json.WriteJson(profile);

            }
        }

        public static bool IsAnyTaskBarTabItemInStartMenu(this List<TaskbarTab> tabs)
        {
            foreach (var item in tabs)
            {
                if (File.Exists(item.GetShortcutPath()))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
