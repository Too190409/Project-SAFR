using System;
using System.Xml.Serialization;

namespace SAFR.Characters
{
    [Serializable]
    public sealed class OutfitPreset
    {
        [XmlAttribute("id")]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [XmlAttribute("name")]
        public string Name { get; set; } = "New Outfit";

        [XmlElement("Clothing")]
        public CharacterClothing Clothing { get; set; } = new CharacterClothing();
    }
}
