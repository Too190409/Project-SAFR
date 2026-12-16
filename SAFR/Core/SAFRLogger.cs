using System;
using System.IO;

namespace SAFR.Core
{
    internal static class SAFRLogger
    {
        private static readonly object Sync = new object();

        public static void Info(string message) => Write("INFO", message);
        public static void Warn(string message) => Write("WARN", message);
        public static void Error(string message) => Write("ERROR", message);

        private static void Write(string level, string message)
        {
            try
            {
                Directory.CreateDirectory(SAFRPaths.Logs);
                string file = Path.Combine(SAFRPaths.Logs, "SAFR.log");
                string line = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss}] [{1}] {2}{3}",
                    DateTime.Now, level, message, Environment.NewLine);

                lock (Sync)
                {
                    File.AppendAllText(file, line);
                }
            }
            catch
            {
                // Logging must never crash the game script.
            }
        }
    }
}
