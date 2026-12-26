using System.Text.RegularExpressions;

namespace FoxyWebAppManager.Extensions
{
    public static class StringExtensions
    {
        extension(string s)
        {
            public bool IsUrl()
            {
                string pattern = @"^https?:\/\/[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}(:[0-9]+)?(\/.*)?$";
                return Regex.IsMatch(s, pattern);
            }

            /// <summary>
            /// Replaces characters that Windows does not allow in file names
            /// </summary>
            /// <returns></returns>
            public string ToFileName()
                => Regex.Replace(s, @"[<>:""/\\|?*\x00-\x1F]", "_").TrimEnd('.', ' ');

            public string ToUriSchemeString()
            {
                if (!s.StartsWith("https://") && !s.StartsWith("http://"))
                {
                    return $"https://{s}";
                }
                return s;
            }
        }
    }
}
