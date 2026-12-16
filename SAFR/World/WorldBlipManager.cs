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
            foreach (var agency in AgencyLocationCatalog.Load())
                AddBlip(agency.X, agency.Y, agency.Z, agency.Name, AgencySprite, AgencyColour);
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

    internal sealed class AgencyLocation
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
    }

    internal static class AgencyLocationCatalog
    {
        public static IReadOnlyList<AgencyLocation> Load()
        {
            var locations = new Dictionary<string, AgencyLocation>(StringComparer.OrdinalIgnoreCase);
            string defaultFile = Path.Combine(SAFRPaths.Data, "agency.xml");
            string customFile = Path.Combine(SAFRPaths.CustomData, "agency.xml");

            LoadFile(defaultFile, locations);
            LoadFile(customFile, locations);

            return locations.Values.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
        }

        private static void LoadFile(string path, IDictionary<string, AgencyLocation> locations)
        {
            if (!File.Exists(path))
                return;

            try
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

                XmlNodeList nodes = document.SelectNodes("/Agencies/Agency");
                if (nodes == null)
                    return;

                foreach (XmlNode node in nodes)
                {
                    string id = ReadValue(node, "id", "Id");
                    string name = ReadValue(node, "name", "Name");
                    float x, y, z;
                    if (string.IsNullOrWhiteSpace(name) ||
                        !TryReadCoordinate(node, "x", "X", out x) ||
                        !TryReadCoordinate(node, "y", "Y", out y) ||
                        !TryReadCoordinate(node, "z", "Z", out z))
                    {
                        SAFRLogger.Warn("Skipping invalid agency entry in " + Path.GetFileName(path) + ".");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(id))
                        id = name.Trim();

                    locations[id.Trim()] = new AgencyLocation
                    {
                        Id = id.Trim(),
                        Name = name.Trim(),
                        X = x,
                        Y = y,
                        Z = z
                    };
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not load agency blips from '" + path + "': " + ex.Message);
            }
        }

        private static string ReadValue(XmlNode node, string attribute, string element)
        {
            var attr = node.Attributes == null ? null : node.Attributes[attribute];
            if (attr != null && !string.IsNullOrWhiteSpace(attr.Value))
                return attr.Value;

            var child = node.SelectSingleNode(element);
            return child == null ? null : child.InnerText;
        }

        private static bool TryReadCoordinate(XmlNode node, string attribute, string element, out float value)
        {
            string raw = ReadValue(node, attribute, element);
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
