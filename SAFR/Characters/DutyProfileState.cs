using System;

namespace SAFR.Characters
{
    /// <summary>
    /// Pure profile rules for keeping civilian and duty outfits isolated.
    /// This class intentionally has no GTA runtime dependency so the rules
    /// can be covered by the regression test executable.
    /// </summary>
    internal static class DutyProfileState
    {
        public static CharacterClothing GetOutfit(CharacterData character, bool onDuty)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            return onDuty ? character.DutyUniform : character.Clothing;
        }

        public static void SetOutfit(CharacterData character, bool onDuty, CharacterClothing clothing)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            if (onDuty)
                character.DutyUniform = Clone(clothing);
            else
                character.Clothing = Clone(clothing);
        }

        public static bool EnsureDutyUniform(CharacterData character)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            if (character.DutyUniform != null)
                return false;

            character.DutyUniform = Clone(character.Clothing);
            return true;
        }

        public static CharacterClothing Clone(CharacterClothing source)
        {
            var result = new CharacterClothing
            {
                Components = new VariationData[12],
                Props = new VariationData[8]
            };

            for (int i = 0; i < result.Components.Length; i++)
            {
                VariationData item = source != null && source.Components != null && i < source.Components.Length
                    ? source.Components[i] : null;
                result.Components[i] = item == null
                    ? new VariationData { Id = i, Drawable = -1 }
                    : new VariationData { Id = i, Drawable = item.Drawable, Texture = item.Texture, Palette = item.Palette };
            }

            for (int i = 0; i < result.Props.Length; i++)
            {
                VariationData item = source != null && source.Props != null && i < source.Props.Length
                    ? source.Props[i] : null;
                result.Props[i] = item == null
                    ? new VariationData { Id = i, Drawable = -1 }
                    : new VariationData { Id = i, Drawable = item.Drawable, Texture = item.Texture, Palette = item.Palette };
            }

            return result;
        }
    }
}