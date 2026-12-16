using System;
using GTA;
using GTA.Native;
using SAFR.Core;

namespace SAFR.Characters
{
    internal static class CharacterAppearanceApplier
    {
        public static void Apply(Ped ped, CharacterData character)
        {
            if (ped == null || !ped.Exists())
                throw new ArgumentException("A valid ped is required.", nameof(ped));
            if (character == null)
                throw new ArgumentNullException(nameof(character));

            var appearance = character.Appearance ?? new CharacterAppearance();
            var heritage = appearance.Heritage ?? new CharacterHeritage();

            // Freemode head blend must be set before facial features and overlays.
            Function.Call(Hash.SET_PED_HEAD_BLEND_DATA,
                ped.Handle,
                heritage.Mother, heritage.Father, heritage.Third,
                heritage.Mother, heritage.Father, heritage.Third,
                heritage.ShapeMix, heritage.SkinMix, heritage.ThirdMix,
                false);

            ApplyFaceFeatures(ped, appearance.FaceFeatures);
            ApplyHeadOverlays(ped, appearance.HeadOverlays);
            Function.Call((Hash)SAFRNativeHashes.SetPedEyeColor, ped.Handle, appearance.EyeColor);
            ApplyClothing(ped, character.Clothing);
            // Hair is component 2, so apply it after the general clothing array.
            ApplyHair(ped, appearance.Hair);
        }

        private static void ApplyFaceFeatures(Ped ped, float[] features)
        {
            if (features == null)
                return;

            int count = Math.Min(20, features.Length);
            for (int i = 0; i < count; i++)
            {
                float value = Clamp(features[i], -1f, 1f);
                Function.Call((Hash)SAFRNativeHashes.SetPedFaceFeature, ped.Handle, i, value);
            }
        }

        private static void ApplyHeadOverlays(Ped ped, HeadOverlayData[] overlays)
        {
            if (overlays == null)
                return;

            int count = Math.Min(13, overlays.Length);
            for (int i = 0; i < count; i++)
            {
                var overlay = overlays[i];
                if (overlay == null)
                    continue;

                int value = overlay.Value < 0 || overlay.Value > 255 ? 255 : overlay.Value;
                float opacity = Clamp(overlay.Opacity, 0f, 1f);

                Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped.Handle, i, value, opacity);

                if (value != 255)
                {
                    Function.Call((Hash)SAFRNativeHashes.SetPedHeadOverlayColor,
                        ped.Handle,
                        i,
                        overlay.ColorType,
                        overlay.Color,
                        overlay.Highlight);
                }
            }
        }

        private static void ApplyHair(Ped ped, HairData hair)
        {
            if (hair == null)
                return;

            Function.Call(Hash.SET_PED_COMPONENT_VARIATION,
                ped.Handle, 2, Math.Max(0, hair.Drawable), Math.Max(0, hair.Texture), 0);

            Function.Call((Hash)SAFRNativeHashes.SetPedHairColor,
                ped.Handle, Math.Max(0, hair.Color), Math.Max(0, hair.Highlight));
        }

        private static void ApplyClothing(Ped ped, CharacterClothing clothing)
        {
            if (clothing == null)
                return;

            if (clothing.Components != null)
            {
                foreach (var component in clothing.Components)
                {
                    if (component == null || component.Id < 0 || component.Id > 11 || component.Drawable < 0)
                        continue;

                    Function.Call(Hash.SET_PED_COMPONENT_VARIATION,
                        ped.Handle,
                        component.Id,
                        Math.Max(0, component.Drawable),
                        Math.Max(0, component.Texture),
                        Math.Max(0, component.Palette));
                }
            }

            if (clothing.Props != null)
            {
                foreach (var prop in clothing.Props)
                {
                    if (prop == null || prop.Id < 0 || prop.Id > 7)
                        continue;

                    if (prop.Drawable < 0)
                    {
                        Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, prop.Id);
                    }
                    else
                    {
                        Function.Call(Hash.SET_PED_PROP_INDEX,
                            ped.Handle,
                            prop.Id,
                            prop.Drawable,
                            Math.Max(0, prop.Texture),
                            true);
                    }
                }
            }
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return min;
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
