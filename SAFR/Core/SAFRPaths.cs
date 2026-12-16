using System;
using System.IO;

namespace SAFR.Core
{
    internal static class SAFRPaths
    {
        public static readonly string Root =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts", "SAFR");

        public static readonly string Characters = Path.Combine(Root, "chars");
        public static readonly string Callouts = Path.Combine(Root, "callouts");
        public static readonly string Audio = Path.Combine(Root, "audio");
        public static string Data { get { return ResolveLspdfrDataDirectory(); } }
        public static string CustomData
        {
            get
            {
                string custom = Path.Combine(Data, "custom");
                if (Directory.Exists(custom))
                    return custom;
                string legacyCustom = Path.Combine(Data, "Custom");
                return Directory.Exists(legacyCustom) ? legacyCustom : custom;
            }
        }
        public static readonly string Logs = Path.Combine(Root, "Logs");
        public static readonly string Settings = Path.Combine(Root, "settings.ini");

        // Prefer the installed LSPDFR data; otherwise use the bundled copy
        // deployed beside SAFR.dll, then fall back to legacy SAFR/Data.
        public static string ResolveLspdfrDataDirectory()
        {
            string scriptsDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string gameDirectory = Directory.GetParent(scriptsDirectory)?.FullName;
            string[] candidates =
            {
                gameDirectory == null ? null : Path.Combine(gameDirectory, "LSPDFR", "data"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LSPDFR", "data"),
                Path.Combine(Root, "Data")
            };

            foreach (string candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(candidate) && Directory.Exists(candidate) &&
                    (File.Exists(Path.Combine(candidate, "agency.xml")) ||
                     File.Exists(Path.Combine(candidate, "outfits.xml")) ||
                     File.Exists(Path.Combine(candidate, "stations.xml"))))
                    return candidate;
            }

            return Path.Combine(Root, "Data");
        }

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Characters);
            Directory.CreateDirectory(Callouts);
            Directory.CreateDirectory(Audio);
            if (!Directory.Exists(Data))
                Directory.CreateDirectory(Data);
            if (!Directory.Exists(CustomData))
                Directory.CreateDirectory(CustomData);
            Directory.CreateDirectory(Logs);

            if (!File.Exists(Settings))
            {
                File.WriteAllText(Settings,
                    "[General]\r\n" +
                    "MaxCharacters=4\r\n\r\n" +
                    "[Controls]\r\n" +
                    "MenuKey=F10\r\n\r\n" +
                    "[Clothing]\r\n" +
                    "StartingCash=5000\r\n" +
                    "ComponentPrice=50\r\n" +
                    "PropPrice=25\r\n" +
                    "InteractionRadius=2.0\r\n\r\n" +
                    "[Stations]\r\n" +
                    "InteractionRadius=2.0\r\n\r\n" +
                    "[Debug]\r\n" +
                    "EnableLogging=true\r\n");
            }
        }
    }
}