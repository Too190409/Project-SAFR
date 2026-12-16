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

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Characters);
            Directory.CreateDirectory(Callouts);
            Directory.CreateDirectory(Audio);
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(CustomData);
            Directory.CreateDirectory(Logs);
        }
    }
}
