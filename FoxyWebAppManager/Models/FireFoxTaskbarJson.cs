using System.Text.Json;
using System.Text.Json.Serialization;

namespace FoxyWebAppManager.Models
{

    public class FireFoxTaskbarJson
    {
        public int version { get; set; } = 1;

        /// <summary>
        /// Representet Web-Apps
        /// </summary>
        public List<TaskbarTab> taskbarTabs { get; set; } = [];

        /// <summary>
        /// Keeps properties written by Firefox that this app does not know
        /// </summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; set; }
    }

    public class Scope
    {
        public string hostname { get; set; } = null!;

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; set; }
    }

    public class TaskbarTab
    {
        public string id { get; set; } = Guid.NewGuid().ToString();
        public List<Scope> scopes { get; set; } = [];
        public int userContextId { get; set; }
        public string startUrl { get; set; } = null!;

        /// <summary>
        /// Visible name, Firefox uses it as window title
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? name { get; set; }

        [JsonIgnore]
        public string DisplayName
            => !string.IsNullOrWhiteSpace(name) ? name : scopes.FirstOrDefault()?.hostname ?? startUrl;

        /// <summary>
        /// Can be missing when Firefox has not created a shortcut.
        /// Must not be written as null, Firefox rejects the whole file otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? shortcutRelativePath { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; set; }

        public override bool Equals(object? obj)
        {
            return obj is TaskbarTab tab &&
                   shortcutRelativePath == tab.shortcutRelativePath;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(shortcutRelativePath);
        }
    }
}