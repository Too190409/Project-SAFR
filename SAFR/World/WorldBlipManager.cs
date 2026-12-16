using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using GTA;
using GTA.Native;
using SAFR.Clothing;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class WorldBlipManager
    {
        private const int ClothingSprite = 73;
        private const int AgencySprite = 60;
        private const int ClothingColour = 47;
        private const int AgencyColour = 3;

        private readonly List<int> _handles = new List<int>();
        private bool _disposed;

        public WorldBlipManager()
        {
            CreateClothingBlips();
            CreateAgencyBlips();
        }

        private void CreateClothingBlips()
        {
            foreach (var store in ClothingStoreCatalog.All)
                AddBlip(store.Position.X, store.Position.Y, store.Position.Z,
                    store.Name, ClothingSprite, ClothingColour);
        }

        private void CreateAgencyBlips()
        {
            foreach (var station in LspdfrStationCatalog.Load())
                AddBlip(station.X, station.Y, station.Z, station.Label, AgencySprite, AgencyColour);
        }

        private void AddBlip(float x, float y, float z, string label, int sprite, int colour)
        {
            int handle = Function.Call<int>((Hash)0x5A039BB0BCA604B6, x, y, z);
            if (handle == 0)
            {
                SAFRLogger.Warn("Could not create map blip: " + label);
                return;
            }

            Function.Call((Hash)0xDF735600A4696DAF, handle, sprite);
            Function.Call((Hash)0x03D7FB09E75D6B7E, handle, colour);
            Function.Call((Hash)0xBE8BE4FE60E27B72, handle, true);
            Function.Call((Hash)0xF9113A30DE5C6670, "STRING");
            Function.Call((Hash)0x6C188BE134E074AA, label ?? "SAFR Location");
            Function.Call((Hash)0xBC38B49BCB83BC9B, handle);
            _handles.Add(handle);
        }

        public void Shutdown()
        {
            if (_disposed)
                return;

            foreach (int handle in _handles)
            {
                if (Function.Call<bool>((Hash)0xA6DB27D19ECBB7DA, handle))
                    Function.Call((Hash)0x86A652570E5F25DD, handle);
            }

            _handles.Clear();
            _disposed = true;
        }
    }

    internal sealed class AgencyDefinition
    {
        public string ScriptName { get; set; }
        public string Name { get; set; }
        public string ShortName { get; set; }
    }

    internal sealed class AgencyStationBlip
    {
        public string ScriptName { get; set; }
        public string AgencyScriptName { get; set; }
        public string Label { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
    }

    // Reads the LSPDFR 0.4 data layout:
    // agency.xml describes agencies; stations.xml owns station Position values.
    // Files in Data/Custom follow LSPDFR's suffix convention and merge by ScriptName.
    internal static class LspdfrStationCatalog
    {
        public static IReadOnlyList<AgencyStationBlip> Load()
        {
            var agencies = new Dictionary<string, AgencyDefinition>(StringComparer.OrdinalIgnoreCase);
            var stations = new Dictionary<string, AgencyStationBlip>(StringComparer.OrdinalIgnoreCase);

            LoadAgencyFile(Path.Combine(SAFRPaths.Data, "agency.xml"), agencies);
            foreach (string file in GetCustomFiles("agency"))
                LoadAgencyFile(file, agencies);

            LoadStationFile(Path.Combine(SAFRPaths.Data, "stations.xml"), stations, agencies);
            foreach (string file in GetCustomFiles("stations"))
                LoadStationFile(file, stations, agencies);

            return stations.Values
                .OrderBy(station => station.Label, StringComparer.OrdinalIgnoreCase)
                .ToList().AsReadOnly();
        }

        private static IEnumerable<string> GetCustomFiles(string prefix)
        {
            if (!Directory.Exists(SAFRPaths.CustomData))
                return Enumerable.Empty<string>();

            return Directory.GetFiles(SAFRPaths.CustomData, prefix + "*.xml", SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
        }

        private static void LoadAgencyFile(string path, IDictionary<string, AgencyDefinition> agencies)
        {
            if (!File.Exists(path))
                return;

            try
            {
                XmlDocument document = LoadXml(path);
                XmlNodeList nodes = document.SelectNodes("//Agency");
                if (nodes == null)
                    return;

                foreach (XmlNode node in nodes)
                {
                    string scriptName = ReadElement(node, "ScriptName");
                    string name = ReadElement(node, "Name");
                    if (string.IsNullOrWhiteSpace(scriptName) || string.IsNullOrWhiteSpace(name))
                        continue;

                    agencies[scriptName.Trim()] = new AgencyDefinition
                    {
                        ScriptName = scriptName.Trim(),
                        Name = name.Trim(),
                        ShortName = ReadElement(node, "ShortName")?.Trim()
                    };
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse LSPDFR agency file '" + path + "': " + ex.Message);
            }
        }

        private static void LoadStationFile(
            string path,
            IDictionary<string, AgencyStationBlip> stations,
            IDictionary<string, AgencyDefinition> agencies)
        {
            if (!File.Exists(path))
                return;

            try
            {
                XmlDocument document = LoadXml(path);
                XmlNodeList nodes = document.SelectNodes("//Station");
                if (nodes == null)
                    return;

                foreach (XmlNode node in nodes)
                {
                    string name = ReadElement(node, "Name");
                    string scriptName = ReadElement(node, "ScriptName");
                    string agencyRef = ReadElement(node, "Agency");
                    float x, y, z;

                    if (string.IsNullOrWhiteSpace(name) ||
                        !TryParsePosition(ReadElement(node, "Position"), out x, out y, out z))
                    {
                        SAFRLogger.Warn("Skipping station with missing Name or invalid Position in " + Path.GetFileName(path) + ".");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(scriptName))
                        scriptName = name.Trim();

                    AgencyDefinition agency;
                    string label = name.Trim();
                    if (!string.IsNullOrWhiteSpace(agencyRef) && agencies.TryGetValue(agencyRef.Trim(), out agency))
                    {
                        string shortName = string.IsNullOrWhiteSpace(agency.ShortName) ? agency.ScriptName : agency.ShortName;
                        label += " (" + shortName + ")";
                    }
                    else if (!string.IsNullOrWhiteSpace(agencyRef))
                    {
                        SAFRLogger.Warn("Station '" + name + "' references agency '" + agencyRef +
                            "' which was not found in loaded agency XML.");
                    }

                    stations[scriptName.Trim()] = new AgencyStationBlip
                    {
                        ScriptName = scriptName.Trim(),
                        AgencyScriptName = agencyRef == null ? string.Empty : agencyRef.Trim(),
                        Label = label,
                        X = x,
                        Y = y,
                        Z = z
                    };
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse LSPDFR station file '" + path + "': " + ex.Message);
            }
        }

        private static XmlDocument LoadXml(string path)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true
            };

            var document = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(path, settings))
                document.Load(reader);
            return document;
        }

        private static string ReadElement(XmlNode node, string elementName)
        {
            XmlNode child = node.SelectSingleNode(elementName);
            return child == null ? null : child.InnerText;
        }

        private static bool TryParsePosition(string raw, out float x, out float y, out float z)
        {
            x = y = z = 0f;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string[] parts = raw.Split(',');
            if (parts.Length != 3)
                return false;

            return TryParseCoordinate(parts[0], out x) &&
                   TryParseCoordinate(parts[1], out y) &&
                   TryParseCoordinate(parts[2], out z);
        }

        private static bool TryParseCoordinate(string raw, out float value)
        {
            string normalized = (raw ?? string.Empty).Trim();
            if (normalized.EndsWith("f", StringComparison.OrdinalIgnoreCase))
                normalized = normalized.Substring(0, normalized.Length - 1).Trim();

            return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
