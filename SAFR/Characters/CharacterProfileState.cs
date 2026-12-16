using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace SAFR.Characters
{
    [Serializable]
    public sealed class CharacterProfileState
    {
        [XmlElement("InventoryPreset")]
        public string InventoryPreset { get; set; }

        [XmlElement("Stats")]
        public CharacterStats Stats { get; set; } = new CharacterStats();

        [XmlArray("Inventory")]
        [XmlArrayItem("Item")]
        public List<InventoryItemData> Inventory { get; set; } = new List<InventoryItemData>();

        [XmlArray("Weapons")]
        [XmlArrayItem("Weapon")]
        public List<OwnedWeaponData> Weapons { get; set; } = new List<OwnedWeaponData>();
    }

    [Serializable]
    public sealed class CharacterStats
    {
        public int Health { get; set; } = 200;
        public int Armor { get; set; }
        public float Stamina { get; set; } = 100f;
        public float Strength { get; set; }
        public float LungCapacity { get; set; }
        public float Driving { get; set; }
        public float Flying { get; set; }
        public float Shooting { get; set; }
        public int WantedLevel { get; set; }
    }

    [Serializable]
    public sealed class InventoryItemData
    {
        [XmlAttribute("id")]
        public string ItemId { get; set; }

        [XmlAttribute("quantity")]
        public int Quantity { get; set; }

        [XmlAttribute("metadata")]
        public string Metadata { get; set; }
    }

    [Serializable]
    public sealed class OwnedWeaponData
    {
        [XmlAttribute("hash")]
        public string WeaponHash { get; set; }

        [XmlAttribute("ammo")]
        public int Ammo { get; set; }

        [XmlAttribute("equipped")]
        public bool Equipped { get; set; }
    }
}
