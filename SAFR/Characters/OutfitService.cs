using System;
using System.Linq;
using GTA;
using GTA.Native;

namespace SAFR.Characters
{
    internal sealed class OutfitService
    {
        private readonly CharacterService _characters;

        public OutfitService(CharacterService characters)
        {
            _characters = characters ?? throw new ArgumentNullException(nameof(characters));
        }

        public CharacterClothing CaptureCurrent(Ped ped)
        {
            if (ped == null || !ped.Exists())
                throw new ArgumentException("A valid player ped is required.", nameof(ped));

            var clothing = new CharacterClothing
            {
                Components = new VariationData[12],
                Props = new VariationData[8]
            };

            for (int i = 0; i < clothing.Components.Length; i++)
            {
                clothing.Components[i] = new VariationData
                {
                    Id = i,
                    Drawable = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped.Handle, i),
                    Texture = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped.Handle, i),
                    Palette = Function.Call<int>(Hash.GET_PED_PALETTE_VARIATION, ped.Handle, i)
                };
            }

            for (int i = 0; i < clothing.Props.Length; i++)
            {
                clothing.Props[i] = new VariationData
                {
                    Id = i,
                    Drawable = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped.Handle, i),
                    Texture = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, ped.Handle, i),
                    Palette = 0
                };
            }

            return clothing;
        }

        public void Apply(Ped ped, CharacterClothing clothing)
        {
            if (ped == null || !ped.Exists() || clothing == null)
                return;

            if (clothing.Components != null)
            {
                foreach (var item in clothing.Components)
                {
                    if (item == null || item.Id < 0 || item.Id > 11 || item.Drawable < 0)
                        continue;

                    int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped.Handle, item.Id);
                    if (item.Drawable >= count)
                        continue;

                    int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped.Handle, item.Id, item.Drawable);
                    int texture = textures <= 0 ? 0 : Math.Max(0, Math.Min(item.Texture, textures - 1));
                    Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, item.Id, item.Drawable, texture, Math.Max(0, item.Palette));
                }
            }

            if (clothing.Props != null)
            {
                foreach (var item in clothing.Props)
                {
                    if (item == null || item.Id < 0 || item.Id > 7)
                        continue;

                    if (item.Drawable < 0)
                    {
                        Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, item.Id);
                        continue;
                    }

                    int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped.Handle, item.Id);
                    if (item.Drawable >= count)
                        continue;

                    int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped.Handle, item.Id, item.Drawable);
                    int texture = textures <= 0 ? 0 : Math.Max(0, Math.Min(item.Texture, textures - 1));
                    Function.Call(Hash.SET_PED_PROP_INDEX, ped.Handle, item.Id, item.Drawable, texture, true);
                }
            }
        }

        public OutfitPreset SavePreset(CharacterData character, string name, CharacterClothing clothing)
        {
            EnsureCharacter(character);
            name = NormalizeName(name);
            if (character.OutfitPresets.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("An outfit with that name already exists.");

            var preset = new OutfitPreset
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                Clothing = Clone(clothing)
            };
            character.OutfitPresets.Add(preset);
            _characters.Save(character);
            return preset;
        }

        public void UpdatePreset(CharacterData character, string id, CharacterClothing clothing)
        {
            EnsureCharacter(character);
            var preset = character.OutfitPresets.FirstOrDefault(x => x.Id == id);
            if (preset == null)
                throw new InvalidOperationException("The selected outfit preset no longer exists.");

            preset.Clothing = Clone(clothing);
            _characters.Save(character);
        }

        public bool DeletePreset(CharacterData character, string id)
        {
            EnsureCharacter(character);
            var preset = character.OutfitPresets.FirstOrDefault(x => x.Id == id);
            if (preset == null)
                return false;

            character.OutfitPresets.Remove(preset);
            _characters.Save(character);
            return true;
        }

        public static CharacterClothing Clone(CharacterClothing source)
        {
            var result = new CharacterClothing
            {
                Components = new VariationData[12],
                Props = new VariationData[8]
            };

            for (int i = 0; i < 12; i++)
            {
                var item = source != null && source.Components != null && i < source.Components.Length
                    ? source.Components[i] : null;
                result.Components[i] = item == null
                    ? new VariationData { Id = i, Drawable = -1 }
                    : new VariationData { Id = i, Drawable = item.Drawable, Texture = item.Texture, Palette = item.Palette };
            }

            for (int i = 0; i < 8; i++)
            {
                var item = source != null && source.Props != null && i < source.Props.Length
                    ? source.Props[i] : null;
                result.Props[i] = item == null
                    ? new VariationData { Id = i, Drawable = -1 }
                    : new VariationData { Id = i, Drawable = item.Drawable, Texture = item.Texture, Palette = item.Palette };
            }

            return result;
        }

        private static void EnsureCharacter(CharacterData character)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            character.OutfitPresets = character.OutfitPresets ?? new System.Collections.Generic.List<OutfitPreset>();
        }

        private static string NormalizeName(string name)
        {
            name = (name ?? string.Empty).Trim();
            if (name.Length == 0 || name.Length > 32)
                throw new ArgumentException("Outfit name must contain 1-32 characters.", nameof(name));
            return name;
        }
    }
}
