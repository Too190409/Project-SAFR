using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class StationVector
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
    }

    internal sealed class StationSpawnPoint
    {
        public StationVector Position { get; set; }
        public float? Heading { get; set; }
    }

    internal sealed class AmbientSpawnDefinition
    {
        public int Chance { get; set; } = 100;
        public string Type { get; set; }
        public StationSpawnPoint SpawnPoint { get; set; }
        public string Vehicle { get; set; }
        public string PedModel { get; set; }
        public string PedOutfit { get; set; }
        public Dictionary<string, string> PedAttributes { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    internal sealed class AgencyDefinition
    {
        public string ScriptName { get; set; }
        public string Name { get; set; }
        public string ShortName { get; set; }
        public string TextureDictionary { get; set; }
        public string TextureName { get; set; }
        public string Inventory { get; set; }
        public string Parent { get; set; }
        public bool ExcludeFromBackupMenu { get; set; }
        public string BadgeModel { get; set; }
        public string ShieldModel { get; set; }
        public string EvidenceMarkerModel { get; set; }
        public List<AgencyLoadoutDefinition> Loadouts { get; set; } = new List<AgencyLoadoutDefinition>();
    }

    internal sealed class AgencyLoadoutDefinition
    {
        public string Name { get; set; }
        public List<string> Vehicles { get; set; } = new List<string>();
        public List<AgencyPedDefinition> Peds { get; set; } = new List<AgencyPedDefinition>();
        public int? MinimumPeds { get; set; }
        public int? MaximumPeds { get; set; }
        public bool RespondsAsBackup { get; set; }
    }

    internal sealed class AgencyPedDefinition
    {
        public string Model { get; set; }
        public string Outfit { get; set; }
        public int Chance { get; set; } = 100;
        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    // Parsed station data follows the LSPDFR 0.4 Station XML schema.
    // SAFR-only LockerPosition and ArmoryPosition are optional extensions.
    internal sealed class AgencyStationBlip
    {
        public string ScriptName { get; set; }
        public string AgencyScriptName { get; set; }
        public string Name { get; set; }
        public string Label { get; set; }
        public StationVector Position { get; set; }
        public float Heading { get; set; }
        public StationSpawnPoint GaragePosition { get; set; }
        public StationSpawnPoint GarageSpawnPosition { get; set; }
        public StationSpawnPoint DropOffPosition { get; set; }
        public StationVector CamStartOffset { get; set; }
        public StationVector CamEndOffset { get; set; }
        public StationVector CamPointOffset { get; set; }
        public StationVector PrisonBusPosition { get; set; }
        public float? PrisonBusHeading { get; set; }
        public StationVector LockerPosition { get; set; }
        public StationVector ArmoryPosition { get; set; }
        public List<AmbientSpawnDefinition> AmbientSpawns { get; set; } = new List<AmbientSpawnDefinition>();
    }

    // Loads base files first, then Custom files in deterministic filename order.
    // A custom entry with the same ScriptName replaces the base entry.
    internal static class LspdfrStationCatalog
    {
        private static IReadOnlyList<AgencyStationBlip> _cachedStations;
        private static IReadOnlyList<AgencyDefinition> _cachedAgencies;

        public static IReadOnlyList<AgencyDefinition> Agencies
        {
            get
            {
                Load();
                return _cachedAgencies ?? new List<AgencyDefinition>().AsReadOnly();
            }
        }

        public static IReadOnlyList<AgencyStationBlip> Load()
        {
            if (_cachedStations != null)
                return _cachedStations;

            var agencies = new Dictionary<string, AgencyDefinition>(StringComparer.OrdinalIgnoreCase);
            var stations = new Dictionary<string, AgencyStationBlip>(StringComparer.OrdinalIgnoreCase);

            LoadAgencyFile(Path.Combine(SAFRPaths.Data, "agency.xml"), agencies);
            foreach (string file in GetCustomFiles("agency"))
                LoadAgencyFile(file, agencies);

            LoadStationFile(Path.Combine(SAFRPaths.Data, "stations.xml"), stations, agencies);
            foreach (string file in GetCustomFiles("stations"))
                LoadStationFile(file, stations, agencies);

            _cachedAgencies = agencies.Values
                .OrderBy(agency => agency.ScriptName, StringComparer.OrdinalIgnoreCase)
                .ToList().AsReadOnly();
            _cachedStations = stations.Values
                .OrderBy(station => station.Label, StringComparer.OrdinalIgnoreCase)
                .ToList().AsReadOnly();

            SAFRLogger.Info("Loaded " + agencies.Count + " agency definitions and " +
                _cachedStations.Count + " station definitions (base + Custom XML).");
            return _cachedStations;
        }

        private static IEnumerable<string> GetCustomFiles(string prefix)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SAFRPaths.CustomData) || !Directory.Exists(SAFRPaths.CustomData))
                    return Enumerable.Empty<string>();

                return Directory.GetFiles(SAFRPaths.CustomData, prefix + "*.xml", SearchOption.TopDirectoryOnly)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not enumerate Custom " + prefix + " XML files: " + ex.Message);
                return Enumerable.Empty<string>();
            }
        }

        private static void LoadAgencyFile(string path, IDictionary<string, AgencyDefinition> agencies)
        {
            if (!File.Exists(path))
                return;

            try
            {
                XmlDocument document = LoadXml(path);
                foreach (XmlNode node in GetDirectChildren(document.DocumentElement, "Agency"))
                {
                    string scriptName = ReadElement(node, "ScriptName");
                    string name = ReadElement(node, "Name");
                    if (string.IsNullOrWhiteSpace(scriptName) || string.IsNullOrWhiteSpace(name))
                        continue;

                    agencies[scriptName.Trim()] = ParseAgency(node, scriptName.Trim(), name.Trim());
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse LSPDFR agency file '" + path + "': " + ex.Message);
            }
        }

        private static AgencyDefinition ParseAgency(XmlNode node, string scriptName, string name)
        {
            bool excludeFromBackup;
            bool.TryParse(ReadElement(node, "ExcludeFromBackupMenu"), out excludeFromBackup);

            var agency = new AgencyDefinition
            {
                ScriptName = scriptName,
                Name = name,
                ShortName = ReadElement(node, "ShortName")?.Trim(),
                TextureDictionary = ReadElement(node, "TextureDictionary"),
                TextureName = ReadElement(node, "TextureName"),
                Inventory = ReadElement(node, "Inventory"),
                Parent = ReadElement(node, "Parent"),
                ExcludeFromBackupMenu = excludeFromBackup,
                BadgeModel = ReadElement(node, "BadgeModel"),
                ShieldModel = ReadElement(node, "ShieldModel"),
                EvidenceMarkerModel = ReadElement(node, "EvidenceMarkerModel")
            };

            foreach (XmlNode loadoutNode in GetDirectChildren(node, "Loadout"))
            {
                var loadout = new AgencyLoadoutDefinition
                {
                    Name = ReadElement(loadoutNode, "Name")
                };

                XmlNode vehiclesNode = GetDirectChildren(loadoutNode, "Vehicles").FirstOrDefault();
                if (vehiclesNode != null)
                {
                    foreach (XmlNode vehicleNode in GetDirectChildren(vehiclesNode, "Vehicle"))
                    {
                        string vehicle = vehicleNode.InnerText.Trim();
                        if (vehicle.Length > 0)
                            loadout.Vehicles.Add(vehicle);
                    }
                }

                XmlNode pedsNode = GetDirectChildren(loadoutNode, "Peds").FirstOrDefault();
                if (pedsNode != null)
                {
                    foreach (XmlNode pedNode in GetDirectChildren(pedsNode, "Ped"))
                    {
                        int pedChance = 100;
                        string chanceText = GetAttribute(pedNode, "chance");
                        if (!string.IsNullOrWhiteSpace(chanceText) &&
                            (!int.TryParse(chanceText, NumberStyles.Integer, CultureInfo.InvariantCulture, out pedChance) ||
                             pedChance < 0 || pedChance > 100))
                            continue;
                        var ped = new AgencyPedDefinition
                        {
                            Model = pedNode.InnerText.Trim(),
                            Outfit = GetAttribute(pedNode, "outfit"),
                            Chance = pedChance
                        };
                        if (pedNode.Attributes != null)
                        {
                            foreach (XmlAttribute attribute in pedNode.Attributes)
                                ped.Attributes[attribute.Name] = attribute.Value;
                        }
                        loadout.Peds.Add(ped);
                    }
                }

                XmlNode flagsNode = GetDirectChildren(loadoutNode, "Flags").FirstOrDefault();
                if (flagsNode != null)
                    loadout.RespondsAsBackup = GetDirectChildren(flagsNode, "Flag")
                        .Any(flag => string.Equals(flag.InnerText.Trim(), "RespondsAsBackup", StringComparison.OrdinalIgnoreCase));

                XmlNode numPeds = GetDirectChildren(loadoutNode, "NumPeds").FirstOrDefault();
                if (numPeds != null)
                {
                    int minimum, maximum;
                    if (int.TryParse(GetAttribute(numPeds, "min"), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out minimum))
                        loadout.MinimumPeds = minimum;
                    if (int.TryParse(GetAttribute(numPeds, "max"), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out maximum))
                        loadout.MaximumPeds = maximum;
                }

                agency.Loadouts.Add(loadout);
            }

            return agency;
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
                foreach (XmlNode node in GetDirectChildren(document.DocumentElement, "Station"))
                {
                    string name = ReadElement(node, "Name");
                    string scriptName = ReadElement(node, "ScriptName") ?? ReadElement(node, "Scriptname");
                    string agencyRef = ReadElement(node, "Agency");
                    StationVector position;
                    float heading;

                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(agencyRef) ||
                        !TryParseVector(ReadElement(node, "Position"), out position) ||
                        !TryParseFloat(ReadElement(node, "Heading"), out heading))
                    {
                        SAFRLogger.Warn("Skipping station with missing required Name, Agency, Position, or Heading in " +
                            Path.GetFileName(path) + ".");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(scriptName))
                    {
                        SAFRLogger.Warn("Skipping station '" + name + "' because ScriptName is missing in " +
                            Path.GetFileName(path) + ".");
                        continue;
                    }

                    AgencyDefinition agency;
                    string label = name.Trim();
                    if (!string.IsNullOrWhiteSpace(agencyRef) && agencies.TryGetValue(agencyRef.Trim(), out agency))
                    {
                        string shortName = string.IsNullOrWhiteSpace(agency.ShortName)
                            ? agency.ScriptName : agency.ShortName;
                        label += " (" + shortName + ")";
                    }
                    else if (!string.IsNullOrWhiteSpace(agencyRef))
                    {
                        SAFRLogger.Warn("Station '" + name + "' references agency '" + agencyRef +
                            "' which was not found in loaded agency XML.");
                    }

                    var station = new AgencyStationBlip
                    {
                        ScriptName = scriptName.Trim(),
                        AgencyScriptName = agencyRef == null ? string.Empty : agencyRef.Trim(),
                        Name = name.Trim(),
                        Label = label,
                        Position = position,
                        Heading = heading,
                        GaragePosition = ParseSpawnPoint(ReadElement(node, "GaragePosition")),
                        GarageSpawnPosition = ParseSpawnPoint(ReadElement(node, "GarageSpawnPosition")),
                        DropOffPosition = ParseDropOffPoint(ReadElement(node, "DropOffPosition")),
                        CamStartOffset = ParseOptionalVector(node, "CamStartOffset"),
                        CamEndOffset = ParseOptionalVector(node, "CamEndOffset"),
                        CamPointOffset = ParseOptionalVector(node, "CamPointOffset"),
                        PrisonBusPosition = ParseOptionalVector(node, "PrisonBusPosition"),
                        LockerPosition = ParseOptionalVector(node, "LockerPosition"),
                        ArmoryPosition = ParseOptionalVector(node, "ArmoryPosition"),
                        AmbientSpawns = ParseAmbientSpawns(GetDirectChildren(node, "AmbientSpawns").FirstOrDefault())
                    };

                    float prisonBusHeading;
                    if (TryParseFloat(ReadElement(node, "PrisonBusHeading"), out prisonBusHeading))
                        station.PrisonBusHeading = prisonBusHeading;

                    stations[station.ScriptName] = station;
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse LSPDFR station file '" + path + "': " + ex.Message);
            }
        }

        private static List<AmbientSpawnDefinition> ParseAmbientSpawns(XmlNode container)
        {
            var result = new List<AmbientSpawnDefinition>();
            if (container == null)
                return result;

            foreach (XmlNode node in GetDirectChildren(container, "SpawnPoint"))
            {
                StationVector position;
                float heading;
                if (!TryParseVector(GetAttribute(node, "position"), out position) ||
                    !TryParseFloat(GetAttribute(node, "heading"), out heading))
                {
                    SAFRLogger.Warn("Ignoring AmbientSpawns entry with invalid position or heading.");
                    continue;
                }

                int chance;
                if (!int.TryParse(GetAttribute(node, "chance"), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out chance))
                    chance = 100;

                XmlNode vehicle = GetDirectChildren(node, "Vehicle").FirstOrDefault();
                XmlNode ped = GetDirectChildren(node, "Ped").FirstOrDefault();
                result.Add(new AmbientSpawnDefinition
                {
                    Chance = Math.Max(0, Math.Min(100, chance)),
                    Type = GetAttribute(node, "type"),
                    SpawnPoint = new StationSpawnPoint { Position = position, Heading = heading },
                    Vehicle = vehicle == null ? null : vehicle.InnerText.Trim(),
                    PedModel = ped == null ? null : ped.InnerText.Trim(),
                    PedOutfit = ped == null ? null : GetAttribute(ped, "outfit"),
                    PedAttributes = ReadAttributes(ped)
                });
            }

            return result;
        }

        private static StationVector ParseOptionalVector(XmlNode node, string elementName)
        {
            StationVector value;
            string raw = ReadElement(node, elementName);
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            if (!TryParseVector(raw, out value))
            {
                SAFRLogger.Warn("Ignoring invalid optional station element " + elementName + ".");
                return null;
            }
            return value;
        }

        private static StationSpawnPoint ParseDropOffPoint(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            string[] parts = raw.Split(';');
            StationVector position;
            if (!TryParseVector(parts[0], out position))
            {
                SAFRLogger.Warn("Ignoring invalid station DropOffPosition value: " + raw);
                return null;
            }

            float heading;
            float? parsedHeading = null;
            if (parts.Length > 1)
            {
                if (parts.Length != 2 || !TryParseFloat(parts[1], out heading))
                {
                    SAFRLogger.Warn("Ignoring invalid station DropOffPosition heading: " + raw);
                    return null;
                }
                parsedHeading = heading;
            }

            return new StationSpawnPoint { Position = position, Heading = parsedHeading };
        }

        private static StationSpawnPoint ParseSpawnPoint(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            string[] parts = raw.Split(';');
            StationVector position;
            float heading;
            if (parts.Length != 2 || !TryParseVector(parts[0], out position) ||
                !TryParseFloat(parts[1], out heading))
            {
                SAFRLogger.Warn("Ignoring invalid station SpawnPoint value: " + raw);
                return null;
            }

            return new StationSpawnPoint { Position = position, Heading = heading };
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

        private static IEnumerable<XmlNode> GetDirectChildren(XmlNode parent, string elementName)
        {
            if (parent == null)
                yield break;

            foreach (XmlNode child in parent.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element &&
                    child.LocalName.Equals(elementName, StringComparison.OrdinalIgnoreCase))
                    yield return child;
            }
        }

        private static string ReadElement(XmlNode node, string elementName)
        {
            foreach (XmlNode child in GetDirectChildren(node, elementName))
                return child.InnerText.Trim();
            return null;
        }

        private static string GetAttribute(XmlNode node, string attributeName)
        {
            if (node.Attributes == null)
                return null;

            foreach (XmlAttribute attribute in node.Attributes)
            {
                if (attribute.Name.Equals(attributeName, StringComparison.OrdinalIgnoreCase))
                    return attribute.Value;
            }
            return null;
        }

        private static Dictionary<string, string> ReadAttributes(XmlNode node)
        {
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (node == null || node.Attributes == null)
                return attributes;

            foreach (XmlAttribute attribute in node.Attributes)
                attributes[attribute.Name] = attribute.Value;

            return attributes;
        }

        private static bool TryParseVector(string raw, out StationVector value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            string[] parts = raw.Split(',');
            float x, y, z;
            if (parts.Length != 3 || !TryParseFloat(parts[0], out x) ||
                !TryParseFloat(parts[1], out y) || !TryParseFloat(parts[2], out z))
                return false;

            value = new StationVector { X = x, Y = y, Z = z };
            return true;
        }

        private static bool TryParseFloat(string raw, out float value)
        {
            string normalized = (raw ?? string.Empty).Trim();
            if (normalized.EndsWith("f", StringComparison.OrdinalIgnoreCase))
                normalized = normalized.Substring(0, normalized.Length - 1).Trim();

            return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
