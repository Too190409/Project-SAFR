using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using SAFR.Core;

namespace SAFR.Characters
{
    internal sealed class CharacterRepository
    {
        private readonly string _directory;
        private readonly XmlSerializer _serializer = new XmlSerializer(typeof(CharacterData));

        public CharacterRepository(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                throw new ArgumentException("Character directory is required.", nameof(directory));

            _directory = directory;
            Directory.CreateDirectory(_directory);
        }

        public IReadOnlyList<CharacterData> LoadAll()
        {
            var characters = new List<CharacterData>();

            foreach (string file in Directory.GetFiles(_directory, "*.xml", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (var reader = XmlReader.Create(stream, SecureReaderSettings()))
                    {
                        var character = _serializer.Deserialize(reader) as CharacterData;
                        if (character == null)
                            throw new InvalidDataException("XML did not contain a Character document.");

                        Normalize(character);
                        Validate(character);
                        characters.Add(character);
                    }
                }
                catch (Exception ex)
                {
                    SAFRLogger.Error("Could not load character file '" + Path.GetFileName(file) + "': " + ex.Message);
                }
            }

            return characters
                .OrderBy(c => c.LastName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.FirstName, StringComparer.OrdinalIgnoreCase)
                .Take(4)
                .ToList()
                .AsReadOnly();
        }

        public void Save(CharacterData character)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            Normalize(character);
            Validate(character);

            string destination = Path.Combine(_directory, BuildFileName(character));
            string temporary = destination + ".tmp";
            string backup = destination + ".bak";
            string idSuffix = "_" + character.Id.Substring(0, 8) + ".xml";
            string previousPath = Directory.GetFiles(_directory, "*" + idSuffix, SearchOption.TopDirectoryOnly)
                .FirstOrDefault(path => !string.Equals(path, destination, StringComparison.OrdinalIgnoreCase));

            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = XmlWriter.Create(stream, new XmlWriterSettings
            {
                Encoding = new System.Text.UTF8Encoding(false),
                Indent = true,
                CloseOutput = false
            }))
            {
                _serializer.Serialize(writer, character);
                writer.Flush();
                stream.Flush(true);
            }

            if (File.Exists(destination))
            {
                if (File.Exists(backup))
                    File.Delete(backup);
                File.Replace(temporary, destination, backup, true);
            }
            else if (!string.IsNullOrEmpty(previousPath) && File.Exists(previousPath))
            {
                string previousBackup = previousPath + ".bak";
                if (File.Exists(previousBackup))
                    File.Delete(previousBackup);

                File.Move(previousPath, previousBackup);
                try
                {
                    File.Move(temporary, destination);
                }
                catch
                {
                    if (!File.Exists(previousPath) && File.Exists(previousBackup))
                        File.Move(previousBackup, previousPath);
                    throw;
                }
            }
            else
            {
                File.Move(temporary, destination);
            }
        }

        public bool Delete(CharacterData character)
        {
            if (character == null)
                return false;

            string path = Path.Combine(_directory, BuildFileName(character));
            if (!File.Exists(path))
                return false;

            string deleted = path + ".deleted";
            if (File.Exists(deleted))
                File.Delete(deleted);

            File.Move(path, deleted);
            return true;
        }

        private static XmlReaderSettings SecureReaderSettings()
        {
            return new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true
            };
        }

        private static void Normalize(CharacterData character)
        {
            character.SchemaVersion = 3;
            Guid parsedId;
            character.Id = Guid.TryParse(character.Id, out parsedId)
                ? parsedId.ToString("N") : Guid.NewGuid().ToString("N");
            character.FirstName = CleanName(character.FirstName);
            character.LastName = CleanName(character.LastName);
            character.Model = string.IsNullOrWhiteSpace(character.Model)
                ? (character.Gender == CharacterGender.Female ? "mp_f_freemode_01" : "mp_m_freemode_01")
                : character.Model.Trim();
            character.Agency = string.IsNullOrWhiteSpace(character.Agency) ? "LSPD" : character.Agency.Trim();
            character.ProfileState = character.ProfileState ?? new CharacterProfileState();
            character.ProfileState.Stats = character.ProfileState.Stats ?? new CharacterStats();
            character.ProfileState.Inventory = character.ProfileState.Inventory ?? new List<InventoryItemData>();
            character.ProfileState.Weapons = character.ProfileState.Weapons ?? new List<OwnedWeaponData>();
            character.ProfileState.Inventory.RemoveAll(item => item == null);
            character.ProfileState.Weapons.RemoveAll(weapon => weapon == null);
            foreach (var item in character.ProfileState.Inventory)
            {
                item.ItemId = CleanName(item.ItemId);
                item.Metadata = item.Metadata ?? string.Empty;
            }
            foreach (var weapon in character.ProfileState.Weapons)
                weapon.WeaponHash = CleanName(weapon.WeaponHash);
            character.Appearance = character.Appearance ?? new CharacterAppearance();
            character.Appearance.Heritage = character.Appearance.Heritage ?? new CharacterHeritage();
            character.Appearance.Hair = character.Appearance.Hair ?? new HairData();
            character.Appearance.FaceFeatures = Resize(character.Appearance.FaceFeatures, 20);
            character.Appearance.HeadOverlays = Resize(character.Appearance.HeadOverlays, 13);
            character.Clothing = character.Clothing ?? new CharacterClothing();
            NormalizeClothing(character.Clothing);
            if (character.DutyUniform != null)
                NormalizeClothing(character.DutyUniform);
            character.OutfitPresets = character.OutfitPresets ?? new List<OutfitPreset>();
            character.OutfitPresets.RemoveAll(outfit => outfit == null);
            foreach (var outfit in character.OutfitPresets)
            {
                if (outfit == null)
                    continue;
                Guid outfitId;
                outfit.Id = Guid.TryParse(outfit.Id, out outfitId) ? outfitId.ToString("N") : Guid.NewGuid().ToString("N");
                outfit.Name = CleanName(outfit.Name);
                outfit.Clothing = outfit.Clothing ?? new CharacterClothing();
                NormalizeClothing(outfit.Clothing);
            }

            for (int i = 0; i < character.Appearance.HeadOverlays.Length; i++)
            {
                if (character.Appearance.HeadOverlays[i] == null)
                    character.Appearance.HeadOverlays[i] = new HeadOverlayData { Index = i, Value = 255 };
            }

        }

        private static void NormalizeClothing(CharacterClothing clothing)
        {
            clothing.Components = Resize(clothing.Components, 12);
            clothing.Props = Resize(clothing.Props, 8);

            for (int i = 0; i < clothing.Components.Length; i++)
                if (clothing.Components[i] == null)
                    clothing.Components[i] = new VariationData { Id = i, Drawable = -1 };

            for (int i = 0; i < clothing.Props.Length; i++)
                if (clothing.Props[i] == null)
                    clothing.Props[i] = new VariationData { Id = i, Drawable = -1 };
        }

        private static T[] Resize<T>(T[] source, int length) where T : new()
        {
            var result = new T[length];
            if (source != null)
                Array.Copy(source, result, Math.Min(source.Length, length));
            // Leave reference-type array slots null so the caller can apply
            // type-specific defaults (for example Drawable = -1 for empty props).
            return result;
        }

        private static string CleanName(string value)
        {
            value = (value ?? string.Empty).Trim();
            value = Regex.Replace(value, @"\s+", " ");
            return value;
        }

        private static void Validate(CharacterData character)
        {
            if (string.IsNullOrWhiteSpace(character.FirstName) || character.FirstName.Length > 32)
                throw new InvalidDataException("First name must contain 1-32 characters.");
            if (string.IsNullOrWhiteSpace(character.LastName) || character.LastName.Length > 32)
                throw new InvalidDataException("Last name must contain 1-32 characters.");
            if (character.Gender != CharacterGender.Male && character.Gender != CharacterGender.Female)
                throw new InvalidDataException("Character gender is invalid.");
            if (character.DateOfBirth.Year < 1900 || character.DateOfBirth > DateTime.Today)
                throw new InvalidDataException("Date of birth is invalid.");
            if (character.Appearance.EyeColor < 0 || character.Appearance.EyeColor > 31)
                throw new InvalidDataException("Eye color is outside the supported range.");
            if (character.Cash < 0)
                throw new InvalidDataException("Character cash cannot be negative.");
            if (character.ProfileState.Stats.Health < 0 || character.ProfileState.Stats.Health > 200)
                throw new InvalidDataException("Character health must be between 0 and 200.");
            if (character.ProfileState.Stats.Armor < 0 || character.ProfileState.Stats.Armor > 100)
                throw new InvalidDataException("Character armor must be between 0 and 100.");
            if (character.ProfileState.Stats.WantedLevel < 0 || character.ProfileState.Stats.WantedLevel > 5)
                throw new InvalidDataException("Character wanted level must be between 0 and 5.");
            character.ProfileState.Stats.Stamina = Clamp(character.ProfileState.Stats.Stamina, 0f, 100f);
            character.ProfileState.Stats.Strength = Clamp(character.ProfileState.Stats.Strength, 0f, 100f);
            character.ProfileState.Stats.LungCapacity = Clamp(character.ProfileState.Stats.LungCapacity, 0f, 100f);
            character.ProfileState.Stats.Driving = Clamp(character.ProfileState.Stats.Driving, 0f, 100f);
            character.ProfileState.Stats.Flying = Clamp(character.ProfileState.Stats.Flying, 0f, 100f);
            character.ProfileState.Stats.Shooting = Clamp(character.ProfileState.Stats.Shooting, 0f, 100f);
            if (character.ProfileState.Inventory.Count > 256)
                throw new InvalidDataException("Character inventory cannot contain more than 256 entries.");
            foreach (var item in character.ProfileState.Inventory)
            {
                if (string.IsNullOrWhiteSpace(item.ItemId) || item.ItemId.Length > 64 || item.Quantity < 0 || item.Quantity > 9999)
                    throw new InvalidDataException("Inventory item ID or quantity is invalid.");
                if (item.Metadata.Length > 512)
                    throw new InvalidDataException("Inventory item metadata is too long.");
            }
            if (character.ProfileState.Weapons.Count > 128)
                throw new InvalidDataException("Character cannot own more than 128 weapon records.");
            foreach (var weapon in character.ProfileState.Weapons)
            {
                if (string.IsNullOrWhiteSpace(weapon.WeaponHash) || weapon.WeaponHash.Length > 32 || weapon.Ammo < 0 || weapon.Ammo > 99999)
                    throw new InvalidDataException("Owned weapon data is invalid.");
            }
            if (character.OutfitPresets != null)
            {
                foreach (var outfit in character.OutfitPresets)
                {
                    if (outfit == null || string.IsNullOrWhiteSpace(outfit.Name) || outfit.Name.Length > 32)
                        throw new InvalidDataException("Outfit names must contain 1-32 characters.");
                }
            }

            var heritage = character.Appearance.Heritage;
            if (heritage.Mother < 0 || heritage.Mother > 45 || heritage.Father < 0 || heritage.Father > 45 ||
                heritage.Third < 0 || heritage.Third > 45)
                throw new InvalidDataException("Heritage parent index is outside the supported range.");

            heritage.ShapeMix = Clamp01(heritage.ShapeMix);
            heritage.SkinMix = Clamp01(heritage.SkinMix);
            heritage.ThirdMix = Clamp01(heritage.ThirdMix);

            for (int i = 0; i < character.Appearance.FaceFeatures.Length; i++)
                character.Appearance.FaceFeatures[i] = Clamp(character.Appearance.FaceFeatures[i], -1f, 1f);

            for (int i = 0; i < character.Appearance.HeadOverlays.Length; i++)
            {
                var overlay = character.Appearance.HeadOverlays[i];
                overlay.Index = i;
                overlay.Value = overlay.Value < 0 || overlay.Value > 255 ? 255 : overlay.Value;
                overlay.Opacity = Clamp01(overlay.Opacity);
            }
        }

        private static float Clamp01(float value) { return Clamp(value, 0f, 1f); }
        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return min;
            return Math.Max(min, Math.Min(max, value));
        }

        private static string BuildFileName(CharacterData character)
        {
            string raw = character.FirstName + "_" + character.LastName;
            string safe = Regex.Replace(raw, @"[^A-Za-z0-9_-]", "_");
            safe = Regex.Replace(safe, @"_+", "_").Trim('_');
            if (string.IsNullOrWhiteSpace(safe)) safe = "Character";
            return safe + "_" + character.Id.Substring(0, Math.Min(8, character.Id.Length)) + ".xml";
        }
    }
}
