using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class InventoryWeaponDefinition
    {
        public string Model { get; set; }
        public bool IsStunWeapon { get; set; }
        public int Chance { get; set; } = 100;
        public List<string> Components { get; set; } = new List<string>();
    }

    internal sealed class InventoryDefinition
    {
        public string ScriptName { get; set; }
        public string Name { get; set; }
        public int Armor { get; set; }
        public List<InventoryWeaponDefinition> Weapons { get; set; } = new List<InventoryWeaponDefinition>();
    }

    // Reads the LSPDFR 0.4 inventory schema. Custom definitions replace base
    // inventories with the same ScriptName, matching agency inventory references.
    internal static class InventoryCatalog
    {
        public static IReadOnlyList<InventoryDefinition> Load()
        {
            return Load(SAFRPaths.Data, SAFRPaths.CustomData);
        }

        public static IReadOnlyList<InventoryDefinition> Load(string dataDirectory, string customDirectory)
        {
            var inventories = new Dictionary<string, InventoryDefinition>(StringComparer.OrdinalIgnoreCase);
            LoadFile(Path.Combine(dataDirectory ?? string.Empty, "inventory.xml"), inventories);

            if (!string.IsNullOrWhiteSpace(customDirectory) && Directory.Exists(customDirectory))
            {
                foreach (string file in Directory.GetFiles(customDirectory, "inventory*.xml", SearchOption.TopDirectoryOnly)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    LoadFile(file, inventories);
            }

            return inventories.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
        }

        public static InventoryDefinition Find(IEnumerable<InventoryDefinition> inventories, string scriptName)
        {
            if (inventories == null || string.IsNullOrWhiteSpace(scriptName))
                return null;
            return inventories.FirstOrDefault(x => string.Equals(x.ScriptName, scriptName.Trim(),
                StringComparison.OrdinalIgnoreCase));
        }

        private static void LoadFile(string path, IDictionary<string, InventoryDefinition> inventories)
        {
            if (!File.Exists(path))
                return;

            try
            {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                var document = new XmlDocument { XmlResolver = null };
                using (XmlReader reader = XmlReader.Create(path, settings))
                    document.Load(reader);

                foreach (XmlNode node in Children(document.DocumentElement, "Inventory"))
                {
                    string scriptName = Read(node, "ScriptName");
                    string name = Read(node, "Name");
                    if (string.IsNullOrWhiteSpace(scriptName) || string.IsNullOrWhiteSpace(name))
                        continue;

                    var definition = new InventoryDefinition
                    {
                        ScriptName = scriptName.Trim(),
                        Name = name.Trim()
                    };

                    foreach (XmlNode weaponNode in node.ChildNodes.Cast<XmlNode>()
                        .Where(x => IsName(x, "Weapon") || IsName(x, "StunWeapon")))
                    {
                        bool stun = IsName(weaponNode, "StunWeapon");
                        string model = Read(weaponNode, "Model");
                        if (string.IsNullOrWhiteSpace(model))
                            model = weaponNode.InnerText.Trim();
                        if (string.IsNullOrWhiteSpace(model))
                            continue;

                        int chance = 100;
                        string chanceText = Attribute(weaponNode, "chance");
                        if (!string.IsNullOrWhiteSpace(chanceText) &&
                            (!int.TryParse(chanceText, NumberStyles.Integer, CultureInfo.InvariantCulture, out chance) ||
                             chance < 0 || chance > 100))
                            continue;

                        var weapon = new InventoryWeaponDefinition
                        {
                            Model = model.Trim(),
                            IsStunWeapon = stun,
                            Chance = chance
                        };
                        foreach (XmlNode component in Children(weaponNode, "Component"))
                        {
                            string componentName = component.InnerText.Trim();
                            if (componentName.Length > 0)
                                weapon.Components.Add(componentName);
                        }
                        definition.Weapons.Add(weapon);
                    }

                    string armorText = Read(node, "Armor");
                    if (!string.IsNullOrWhiteSpace(armorText))
                    {
                        int armor;
                        if (int.TryParse(armorText, NumberStyles.Integer, CultureInfo.InvariantCulture, out armor))
                            definition.Armor = Math.Max(0, Math.Min(100, armor));
                    }

                    inventories[definition.ScriptName] = definition;
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse LSPDFR inventory file '" + path + "': " + ex.Message);
            }
        }

        private static IEnumerable<XmlNode> Children(XmlNode parent, string name)
        {
            if (parent == null) return Enumerable.Empty<XmlNode>();
            return parent.ChildNodes.Cast<XmlNode>().Where(x => IsName(x, name));
        }

        private static string Read(XmlNode parent, string name)
        {
            return Children(parent, name).Select(x => x.InnerText).FirstOrDefault();
        }

        private static string Attribute(XmlNode node, string name)
        {
            if (node?.Attributes == null) return null;
            foreach (XmlAttribute attribute in node.Attributes)
                if (string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                    return attribute.Value;
            return null;
        }

        private static bool IsName(XmlNode node, string name)
        {
            return node != null && string.Equals(node.LocalName, name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
