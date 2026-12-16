using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace SAFR.Core
{
    internal static class SAFRConfiguration
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Values = Load();

        public static int GetInt(string section, string key, int fallback)
        {
            string value = GetValue(section, key);
            int parsed;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                ? parsed : fallback;
        }

        public static float GetFloat(string section, string key, float fallback)
        {
            string value = GetValue(section, key);
            float parsed;
            return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                   !float.IsNaN(parsed) && !float.IsInfinity(parsed)
                ? parsed : fallback;
        }

        private static string GetValue(string section, string key)
        {
            Dictionary<string, string> entries;
            string value;
            return Values.TryGetValue(section ?? string.Empty, out entries) &&
                   entries.TryGetValue(key ?? string.Empty, out value)
                ? value : null;
        }

        private static Dictionary<string, Dictionary<string, string>> Load()
        {
            var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(SAFRPaths.Settings))
                    return result;

                string currentSection = string.Empty;
                foreach (string rawLine in File.ReadAllLines(SAFRPaths.Settings))
                {
                    string line = (rawLine ?? string.Empty).Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                        continue;

                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        currentSection = line.Substring(1, line.Length - 2).Trim();
                        if (!result.ContainsKey(currentSection))
                            result[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        continue;
                    }

                    int separator = line.IndexOf('=');
                    if (separator <= 0)
                        continue;

                    string key = line.Substring(0, separator).Trim();
                    string value = line.Substring(separator + 1).Trim();
                    if (!result.ContainsKey(currentSection))
                        result[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    result[currentSection][key] = value;
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not read settings.ini: " + ex.Message);
            }

            return result;
        }
    }
}
