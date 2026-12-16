using System;

namespace SAFR.Core
{
    internal static class SAFRPaths
    {
        public static string Data { get; set; }
        public static string CustomData { get; set; }
    }

    internal static class SAFRLogger
    {
        public static void Info(string message) { }
        public static void Warn(string message) { }
        public static void Error(string message) { }
    }
}
