using System;
using System.Xml.Serialization;

namespace SAFR.Characters
{
    [Serializable]
    [XmlRoot("Character")]
    public sealed class CharacterData
    {
        [XmlAttribute("schemaVersion")]
        public int SchemaVersion { get; set; } = 3;

        [XmlElement("Id")]
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [XmlElement("FirstName")]
        public string FirstName { get; set; } = "New";

        [XmlElement("LastName")]
        public string LastName { get; set; } = "Officer";

        [XmlElement("Gender")]
        public CharacterGender Gender { get; set; } = CharacterGender.Male;

        [XmlElement("DateOfBirth")]
        public DateTime DateOfBirth { get; set; } = new DateTime(1995, 1, 1);

        [XmlElement("Model")]
        public string Model { get; set; } = "mp_m_freemode_01";

        [XmlElement("Agency")]
        public string Agency { get; set; } = "LSPD";

        [XmlElement("Appearance")]
        public CharacterAppearance Appearance { get; set; } = new CharacterAppearance();

        // Persistent civilian outfit: the character's last worn off-duty look.
        // Kept separate from the optional agency-issued duty uniform.
        [XmlElement("Clothing")]
        public CharacterClothing Clothing { get; set; } = new CharacterClothing();

        [XmlElement("DutyUniform")]
        public CharacterClothing DutyUniform { get; set; }

        [XmlElement("Cash")]
        public int Cash { get; set; } = 5000;

        [XmlElement("ProfileState")]
        public CharacterProfileState ProfileState { get; set; } = new CharacterProfileState();

        [XmlArray("OutfitPresets")]
        [XmlArrayItem("Outfit")]
        public System.Collections.Generic.List<OutfitPreset> OutfitPresets { get; set; } = new System.Collections.Generic.List<OutfitPreset>();

        [XmlIgnore]
        public string DisplayName
        {
            get { return (FirstName + " " + LastName).Trim(); }
        }
    }

    public enum CharacterGender
    {
        Male,
        Female
    }

    [Serializable]
    public sealed class CharacterAppearance
    {
        [XmlElement("Heritage")]
        public CharacterHeritage Heritage { get; set; } = new CharacterHeritage();

        [XmlArray("FaceFeatures")]
        [XmlArrayItem("Feature")]
        public float[] FaceFeatures { get; set; } = new float[20];

        [XmlArray("HeadOverlays")]
        [XmlArrayItem("Overlay")]
        public HeadOverlayData[] HeadOverlays { get; set; } = new HeadOverlayData[13];

        [XmlElement("Hair")]
        public HairData Hair { get; set; } = new HairData();

        [XmlElement("EyeColor")]
        public int EyeColor { get; set; }
    }

    [Serializable]
    public sealed class CharacterHeritage
    {
        public int Mother { get; set; } = 21;
        public int Father { get; set; } = 3;
        public int Third { get; set; }
        public float ShapeMix { get; set; } = 0.5f;
        public float SkinMix { get; set; } = 0.5f;
        public float ThirdMix { get; set; }
    }

    [Serializable]
    public sealed class HeadOverlayData
    {
        [XmlAttribute("index")]
        public int Index { get; set; }

        [XmlAttribute("value")]
        public int Value { get; set; } = 255;

        [XmlAttribute("opacity")]
        public float Opacity { get; set; }

        [XmlAttribute("colorType")]
        public int ColorType { get; set; }

        [XmlAttribute("color")]
        public int Color { get; set; }

        [XmlAttribute("highlight")]
        public int Highlight { get; set; }
    }

    [Serializable]
    public sealed class HairData
    {
        public int Drawable { get; set; }
        public int Texture { get; set; }
        public int Color { get; set; }
        public int Highlight { get; set; }
    }

    [Serializable]
    public sealed class CharacterClothing
    {
        [XmlArray("Components")]
        [XmlArrayItem("Component")]
        public VariationData[] Components { get; set; } = new VariationData[12];

        [XmlArray("Props")]
        [XmlArrayItem("Prop")]
        public VariationData[] Props { get; set; } = new VariationData[8];
    }

    [Serializable]
    public sealed class VariationData
    {
        [XmlAttribute("id")]
        public int Id { get; set; }

        [XmlAttribute("drawable")]
        public int Drawable { get; set; }

        [XmlAttribute("texture")]
        public int Texture { get; set; }

        [XmlAttribute("palette")]
        public int Palette { get; set; }
    }
}
