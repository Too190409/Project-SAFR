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
        public static readonly string Data = Path.Combine(Root, "Data");
        public static readonly string CustomData = Path.Combine(Data, "Custom");
        public static readonly string Logs = Path.Combine(Root, "Logs");
        public static readonly string Settings = Path.Combine(Root, "settings.ini");

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Characters);
            Directory.CreateDirectory(Callouts);
            Directory.CreateDirectory(Audio);
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(CustomData);
            Directory.CreateDirectory(Logs);

            if (!File.Exists(Settings))
            {
                File.WriteAllText(Settings,
                    "[General]\\r\\nMaxCharacters=4\\r\\n\\r\\n[Controls]\\r\\nMenuKey=F10\\r\\n\\r\\n[Clothing]\\r\\nStartingCash=5000\\r\\nComponentPrice=50\\r\\nPropPrice=25\\r\\nInteractionRadius=2.0\\r\\n\\r\\n[Debug]\\r\\nEnableLogging=true\\r\\n");
            }
        }
    }
}
