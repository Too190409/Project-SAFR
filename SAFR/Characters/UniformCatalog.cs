using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using SAFR.Core;

namespace SAFR.Characters
{
    internal sealed class UniformDefinition
    {
        public string Name { get; set; }
        public string ScriptName { get; set; }
        public string AgencyScriptName { get; set; }
        public string SourceFile { get; set; }
        public List<UniformVariation> Variations { get; set; } = new List<UniformVariation>();
    }

    internal sealed class UniformVariation
    {
        public string Name { get; set; }
        public string ScriptName { get; set; }
        public string Gender { get; set; }
        public string BaseReference { get; set; }
        public CharacterClothing Clothing { get; set; } = new CharacterClothing();
        internal bool IsResolved { get; set; }
        internal bool IsResolving { get; set; }
    }

    internal sealed class UniformSelection
    {
        public string OutfitName { get; set; }
        public string OutfitScriptName { get; set; }
        public string VariationName { get; set; }
        public string VariationScriptName { get; set; }
        public CharacterClothing Clothing { get; set; }

        public string DisplayName
        {
            get { return OutfitName + " - " + VariationName; }
        }
    }

    /// <summary>
    /// Reads the LSPDFR 0.4 Outfit/Variation XML format, including EUP files
    /// commonly named outfits_lspd_eup.xml. GTA drawable IDs are pack-specific.
    /// </summary>
    internal static class UniformCatalog
    {
        public static IReadOnlyList<UniformDefinition> Load(string dataDirectory, string customDirectory)
        {
            var outfits = new Dictionary<string, UniformDefinition>(StringComparer.OrdinalIgnoreCase);
            LoadFile(Path.Combine(dataDirectory ?? string.Empty, "outfits.xml"), outfits);

            if (!string.IsNullOrWhiteSpace(customDirectory) && Directory.Exists(customDirectory))
            {
                foreach (string path in Directory.GetFiles(customDirectory, "outfits*.xml", SearchOption.TopDirectoryOnly)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                    LoadFile(path, outfits);
            }

            ResolveBaseVariations(outfits.Values);
            foreach (string key in outfits.Where(x => x.Value.Variations.All(v => !v.IsResolved))
                .Select(x => x.Key).ToList())
                outfits.Remove(key);

            return outfits.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
        }

        public static IReadOnlyList<UniformSelection> GetAvailable(
            IEnumerable<UniformDefinition> outfits, CharacterData character)
        {
            var result = new List<UniformSelection>();
            if (character == null || outfits == null)
                return result.AsReadOnly();

            string gender = character.Gender == CharacterGender.Female ? "female" : "male";
            foreach (UniformDefinition outfit in outfits)
            {
                if (outfit == null || !AgencyMatches(character.Agency, outfit.AgencyScriptName))
                    continue;

                foreach (UniformVariation variation in outfit.Variations)
                {
                    if (variation == null || !variation.IsResolved ||
                        !string.Equals(variation.Gender, gender, StringComparison.OrdinalIgnoreCase))
                        continue;

                    result.Add(new UniformSelection
                    {
                        OutfitName = outfit.Name,
                        OutfitScriptName = outfit.ScriptName,
                        VariationName = variation.Name,
                        VariationScriptName = variation.ScriptName,
                        Clothing = DutyProfileState.Clone(variation.Clothing)
                    });
                }
            }

            return result.OrderBy(x => x.OutfitName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.VariationName, StringComparer.OrdinalIgnoreCase)
                .ToList().AsReadOnly();
        }

        private static bool AgencyMatches(string characterAgency, string outfitAgency)
        {
            // Unscoped outfits.xml entries are shared by all agencies.
            if (string.IsNullOrWhiteSpace(outfitAgency))
                return true;
            return string.Equals((characterAgency ?? string.Empty).Trim(),
                outfitAgency.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private static void LoadFile(string path, IDictionary<string, UniformDefinition> outfits)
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
                using (XmlReader reader = XmlReader.Create(path, settings))
                    document.Load(reader);

                string agency = GetAgencyFromFileName(path);
                XmlNode root = document.DocumentElement;
                if (root == null)
                    return;

                IEnumerable<XmlNode> outfitNodes = NameIs(root, "Outfit")
                    ? new[] { root }
                    : Children(root, "Outfit");

                foreach (XmlNode node in outfitNodes)
                {
                    string name = Read(node, "Name");
                    string scriptName = Read(node, "ScriptName");
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(scriptName))
                    {
                        SAFRLogger.Warn("Skipping outfit without Name or ScriptName in " + Path.GetFileName(path) + ".");
                        continue;
                    }

                    var outfit = new UniformDefinition
                    {
                        Name = name.Trim(),
                        ScriptName = scriptName.Trim(),
                        AgencyScriptName = agency,
                        SourceFile = path
                    };

                    List<XmlNode> variationGroups = Children(node, "Variations").ToList();
                    if (variationGroups.Count == 0)
                    {
                        SAFRLogger.Warn("Skipping outfit '" + name + "' because Variations is missing.");
                        continue;
                    }

                    // LSPDFR files can split male/female variants into multiple
                    // Variations blocks within the same Outfit.
                    foreach (XmlNode variationNode in variationGroups.SelectMany(group => Children(group, "Variation")))
                    {
                        string variationName = Read(variationNode, "Name");
                        string gender = Read(variationNode, "Gender");
                        if (string.IsNullOrWhiteSpace(variationName) ||
                            (!string.Equals(gender, "male", StringComparison.OrdinalIgnoreCase) &&
                             !string.Equals(gender, "female", StringComparison.OrdinalIgnoreCase)))
                        {
                            SAFRLogger.Warn("Skipping invalid variation in outfit '" + name + "'. Name and Gender (male/female) are required.");
                            continue;
                        }

                        string baseReference = Read(variationNode, "Base");
                        if (string.IsNullOrWhiteSpace(baseReference))
                            baseReference = Attribute(variationNode, "base");

                        var variation = new UniformVariation
                        {
                            Name = variationName.Trim(),
                            ScriptName = Read(variationNode, "ScriptName")?.Trim(),
                            Gender = gender.Trim().ToLowerInvariant(),
                            BaseReference = string.IsNullOrWhiteSpace(baseReference) ? null : baseReference.Trim()
                        };

                        ParseParts(variationNode, variation.Clothing);
                        bool hasParts = variation.Clothing.Components.Any(x => x != null) ||
                                        variation.Clothing.Props.Any(x => x != null);
                        if (!hasParts && string.IsNullOrWhiteSpace(variation.BaseReference))
                        {
                            SAFRLogger.Warn("Skipping empty outfit variation '" + variation.Name + "' in '" + name + "'.");
                            continue;
                        }

                        outfit.Variations.Add(variation);
                    }

                    if (outfit.Variations.Count == 0)
                        continue;

                    // Later custom files intentionally override earlier definitions with the same ScriptName.
                    outfits[outfit.ScriptName] = outfit;
                }
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not parse uniform XML '" + path + "': " + ex.Message);
            }
        }

        private static void ParseParts(XmlNode variationNode, CharacterClothing clothing)
        {
            XmlNode components = Children(variationNode, "Components").FirstOrDefault();
            if (components != null)
            {
                foreach (XmlNode node in Children(components, "Component"))
                {
                    int id, drawable, texture;
                    if (!TryInt(Attribute(node, "id"), out id) || id < 0 || id > 11 ||
                        !TryInt(Attribute(node, "drawable"), out drawable) || drawable < 0 ||
                        !TryOptionalInt(Attribute(node, "texture"), 0, out texture) || texture < 0)
                        continue;

                    clothing.Components[id] = new VariationData { Id = id, Drawable = drawable, Texture = texture, Palette = 0 };
                }
            }

            XmlNode props = Children(variationNode, "Props").FirstOrDefault();
            if (props != null)
            {
                foreach (XmlNode node in Children(props, "Prop"))
                {
                    int id, drawable, texture;
                    if (!TryInt(Attribute(node, "id"), out id) || id < 0 || id > 7 ||
                        !TryInt(Attribute(node, "drawable"), out drawable) || drawable < -1 ||
                        !TryOptionalInt(Attribute(node, "texture"), 0, out texture) || texture < 0)
                        continue;

                    clothing.Props[id] = new VariationData { Id = id, Drawable = drawable, Texture = texture, Palette = 0 };
                }
            }
        }

        private sealed class VariationReference
        {
            public UniformDefinition Outfit { get; set; }
            public UniformVariation Variation { get; set; }
        }

        private static void ResolveBaseVariations(IEnumerable<UniformDefinition> definitions)
        {
            var all = definitions.SelectMany(o => o.Variations.Select(v =>
                new VariationReference { Outfit = o, Variation = v })).ToList();

            foreach (VariationReference item in all)
                Resolve(item, all);
        }

        private static bool Resolve(VariationReference item, IList<VariationReference> all)
        {
            UniformVariation variation = item.Variation;
            if (variation.IsResolved)
                return true;
            if (variation.IsResolving)
            {
                SAFRLogger.Warn("Circular base reference detected for uniform variation '" + variation.Name + "'.");
                return false;
            }

            variation.IsResolving = true;
            if (!string.IsNullOrWhiteSpace(variation.BaseReference))
            {
                string reference = variation.BaseReference.Trim();
                VariationReference parent = all.FirstOrDefault(x =>
                    ReferenceEquals(x.Outfit, item.Outfit) &&
                    (string.Equals(x.Variation.ScriptName, reference, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(x.Outfit.ScriptName + "." + x.Variation.ScriptName,
                        reference, StringComparison.OrdinalIgnoreCase)));

                if (parent == null)
                    parent = all.FirstOrDefault(x =>
                        string.Equals(x.Variation.ScriptName, reference, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(x.Outfit.ScriptName + "." + x.Variation.ScriptName,
                            reference, StringComparison.OrdinalIgnoreCase));

                if (parent == null || !Resolve(parent, all))
                {
                    variation.IsResolving = false;
                    SAFRLogger.Warn("Could not resolve base variation '" + reference +
                        "' for '" + item.Outfit.ScriptName + "." + variation.ScriptName + "'.");
                    return false;
                }

                CharacterClothing merged = DutyProfileState.Clone(parent.Variation.Clothing);
                for (int i = 0; i < variation.Clothing.Components.Length; i++)
                    if (variation.Clothing.Components[i] != null)
                        merged.Components[i] = ClonePart(variation.Clothing.Components[i]);
                for (int i = 0; i < variation.Clothing.Props.Length; i++)
                    if (variation.Clothing.Props[i] != null)
                        merged.Props[i] = ClonePart(variation.Clothing.Props[i]);
                variation.Clothing = merged;
            }

            variation.IsResolving = false;
            variation.IsResolved = true;
            return true;
        }

        private static VariationData ClonePart(VariationData part)
        {
            return new VariationData
            {
                Id = part.Id,
                Drawable = part.Drawable,
                Texture = part.Texture,
                Palette = part.Palette
            };
        }

        private static string GetAgencyFromFileName(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path) ?? string.Empty;
            if (!name.StartsWith("outfits_", StringComparison.OrdinalIgnoreCase))
                return null;

            string suffix = name.Substring("outfits_".Length);
            int separator = suffix.IndexOf('_');
            return (separator < 0 ? suffix : suffix.Substring(0, separator)).Trim();
        }

        private static IEnumerable<XmlNode> Children(XmlNode parent, string name)
        {
            if (parent == null)
                return Enumerable.Empty<XmlNode>();
            return parent.ChildNodes.Cast<XmlNode>().Where(x => NameIs(x, name));
        }

        private static bool NameIs(XmlNode node, string name)
        {
            return node != null && string.Equals(node.LocalName, name, StringComparison.OrdinalIgnoreCase);
        }

        private static string Read(XmlNode parent, string name)
        {
            return Children(parent, name).Select(x => x.InnerText).FirstOrDefault();
        }

        private static string Attribute(XmlNode node, string name)
        {
            if (node?.Attributes == null)
                return null;
            foreach (XmlAttribute attribute in node.Attributes)
                if (string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                    return attribute.Value;
            return null;
        }

        private static bool TryInt(string raw, out int value)
        {
            return int.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out value);
        }

        private static bool TryOptionalInt(string raw, int fallback, out int value)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                value = fallback;
                return true;
            }
            return TryInt(raw, out value);
        }
    }
}