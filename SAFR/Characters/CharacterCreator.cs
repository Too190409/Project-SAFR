using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using LemonUI;
using LemonUI.Menus;
using SAFR.Core;

namespace SAFR.Characters
{
    /// <summary>
    /// In-game freemode character editor. Values are changed in discrete steps
    /// through LemonUI and applied immediately to the player's current ped.
    /// </summary>
    internal sealed class CharacterCreator
    {
        private readonly ObjectPool _pool;
        private readonly NativeMenu _menu;
        private readonly NativeMenu _heritageMenu;
        private readonly NativeMenu _faceMenu;
        private readonly NativeMenu _hairMenu;
        private readonly NativeMenu _clothingMenu;
        private readonly CharacterService _service;
        private CharacterData _character;
        private int _overlayIndex;
        private int _featureIndex;
        private int _componentIndex = 11;
        private int _propIndex;
        private int _cameraHandle = -1;
        private bool _isOpen;

        public CharacterCreator(ObjectPool pool, CharacterService service)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _menu = new NativeMenu("SAFR", "CHARACTER CREATOR", "Customize your officer.");
            _heritageMenu = new NativeMenu("SAFR", "HERITAGE", "Choose parental presets and blend values.");
            _faceMenu = new NativeMenu("SAFR", "FACE & OVERLAYS", "Fine-tune facial structure and overlays.");
            _hairMenu = new NativeMenu("SAFR", "HAIR & EYES", "Customize hairstyle and eye appearance.");
            _clothingMenu = new NativeMenu("SAFR", "CLOTHING & PROPS", "Customize outfit components and accessories.");
            BuildMenu();
            _pool.Add(_menu);
            _pool.Add(_heritageMenu);
            _pool.Add(_faceMenu);
            _pool.Add(_hairMenu);
            _pool.Add(_clothingMenu);
        }

        public bool IsOpen => _isOpen;

        public void Shutdown()
        {
            _menu.Visible = false;
            StopPreviewCamera();
            if (Game.Player.Character.Exists())
                Function.Call(Hash.FREEZE_ENTITY_POSITION, Game.Player.Character.Handle, false);
            _isOpen = false;
            _character = null;
        }

        public bool Open(CharacterData character)
        {
            if (character == null)
                return false;

            _character = character;
            if (!LoadCharacterModel(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Could not load the freemode character model.", 4000);
                return false;
            }

            if (character.Appearance == null)
                character.Appearance = new CharacterAppearance();
            if (character.Clothing == null)
                character.Clothing = new CharacterClothing();

            CharacterAppearanceApplier.Apply(Game.Player.Character, character);
            StartPreviewCamera();
            _menu.Visible = true;
            _isOpen = true;
            Screen.ShowSubtitle("Use the menu to edit appearance. Changes are previewed immediately.", 4500);
            return true;
        }

        private bool LoadCharacterModel(CharacterData character)
        {
            string modelName = character.Gender == CharacterGender.Female
                ? "mp_f_freemode_01"
                : "mp_m_freemode_01";

            var model = new Model(modelName);
            if (!model.IsInCdImage || !model.IsPed || !model.Request(1000))
                return false;

            bool changed = Game.Player.ChangeModel(model);
            model.MarkAsNoLongerNeeded();
            if (!changed)
                return false;

            character.Model = modelName;
            Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, Game.Player.Character.Handle);
            return true;
        }

        private void BuildMenu()
        {
            Add("Heritage: Mother", "Cycle the freemode mother preset.", () =>
            {
                var h = Heritage;
                h.Mother = Next(h.Mother, 0, 21);
                Preview();
                Notify("Mother preset: " + h.Mother);
            });
            Add("Heritage: Father", "Cycle the freemode father preset.", () =>
            {
                var h = Heritage;
                h.Father = Next(h.Father, 0, 23);
                Preview();
                Notify("Father preset: " + h.Father);
            });
            Add("Heritage: Shape Mix", "Adjust facial shape inheritance.", () =>
            {
                Heritage.ShapeMix = NextFloat(Heritage.ShapeMix, 0f, 1f, 0.05f);
                Preview();
                Notify("Shape mix: " + Heritage.ShapeMix.ToString("0.00"));
            });
            Add("Heritage: Shape Mix -", "Decrease facial shape inheritance.", () =>
            {
                Heritage.ShapeMix = PreviousFloat(Heritage.ShapeMix, 0f, 1f, 0.05f);
                Preview();
                Notify("Shape mix: " + Heritage.ShapeMix.ToString("0.00"));
            });
            Add("Heritage: Skin Mix", "Adjust skin tone inheritance.", () =>
            {
                Heritage.SkinMix = NextFloat(Heritage.SkinMix, 0f, 1f, 0.05f);
                Preview();
                Notify("Skin mix: " + Heritage.SkinMix.ToString("0.00"));
            });
            Add("Heritage: Skin Mix -", "Decrease skin tone inheritance.", () =>
            {
                Heritage.SkinMix = PreviousFloat(Heritage.SkinMix, 0f, 1f, 0.05f);
                Preview();
                Notify("Skin mix: " + Heritage.SkinMix.ToString("0.00"));
            });
            Add("Face Feature", "Select the next facial feature (0-19).", () =>
            {
                _featureIndex = (_featureIndex + 1) % 20;
                Notify("Editing face feature " + _featureIndex + ". Activate the value control below.");
            });
            Add("Face Feature Value", "Increase the selected feature; wraps from +1 to -1.", () =>
            {
                var values = Appearance.FaceFeatures;
                if (values == null || values.Length != 20)
                    Appearance.FaceFeatures = values = new float[20];
                values[_featureIndex] = values[_featureIndex] >= 1f ? -1f : Math.Min(1f, values[_featureIndex] + 0.1f);
                Preview();
                Notify("Feature " + _featureIndex + ": " + values[_featureIndex].ToString("0.0"));
            });
            Add("Face Feature Value -", "Decrease the selected facial feature.", () =>
            {
                var values = Appearance.FaceFeatures;
                if (values == null || values.Length != 20)
                    Appearance.FaceFeatures = values = new float[20];
                values[_featureIndex] = values[_featureIndex] <= -1f ? 1f : Math.Max(-1f, values[_featureIndex] - 0.1f);
                Preview();
                Notify("Feature " + _featureIndex + ": " + values[_featureIndex].ToString("0.0"));
            });
            Add("Head Overlay", "Select overlay index (0-12).", () =>
            {
                _overlayIndex = (_overlayIndex + 1) % 13;
                Notify("Editing overlay " + _overlayIndex + ".");
            });
            Add("Overlay Style", "Cycle style; 255 means no overlay.", () =>
            {
                var overlay = GetOverlay(_overlayIndex);
                int styleCount = Function.Call<int>(Hash._GET_NUM_HEAD_OVERLAY_VALUES, _overlayIndex);
                overlay.Value = styleCount <= 0 || overlay.Value >= styleCount - 1 || overlay.Value == 255 ? 0 : overlay.Value + 1;
                Preview();
                Notify("Overlay " + _overlayIndex + " style: " + (overlay.Value == 255 ? "None" : overlay.Value.ToString()));
            });
            Add("Overlay Style -", "Cycle the selected overlay style backwards.", () =>
            {
                var overlay = GetOverlay(_overlayIndex);
                int styleCount = Function.Call<int>(Hash._GET_NUM_HEAD_OVERLAY_VALUES, _overlayIndex);
                overlay.Value = styleCount <= 0 ? 255 : (overlay.Value == 255 || overlay.Value <= 0 ? styleCount - 1 : overlay.Value - 1);
                Preview();
                Notify("Overlay " + _overlayIndex + " style: " + overlay.Value);
            });
            Add("Overlay Opacity", "Increase selected overlay opacity.", () =>
            {
                var overlay = GetOverlay(_overlayIndex);
                overlay.Opacity = overlay.Opacity >= 1f ? 0f : Math.Min(1f, overlay.Opacity + 0.1f);
                Preview();
                Notify("Overlay opacity: " + overlay.Opacity.ToString("0.0"));
            });
            Add("Overlay Opacity -", "Decrease selected overlay opacity.", () =>
            {
                var overlay = GetOverlay(_overlayIndex);
                overlay.Opacity = overlay.Opacity <= 0f ? 1f : Math.Max(0f, overlay.Opacity - 0.1f);
                Preview();
                Notify("Overlay opacity: " + overlay.Opacity.ToString("0.0"));
            });
            Add("Hair Style", "Cycle available hair drawable indices.", () =>
            {
                var hair = Hair;
                int hairCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, Game.Player.Character.Handle, 2);
                hair.Drawable = Next(hair.Drawable, 0, Math.Max(0, hairCount - 1));
                Preview();
                Notify("Hair drawable: " + hair.Drawable);
            });
            Add("Hair Style -", "Cycle available hair drawable indices backwards.", () =>
            {
                int hairCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, Game.Player.Character.Handle, 2);
                Hair.Drawable = Previous(Hair.Drawable, 0, Math.Max(0, hairCount - 1));
                Preview();
                Notify("Hair drawable: " + Hair.Drawable);
            });
            Add("Hair Color", "Cycle hair color palette.", () =>
            {
                Hair.Color = Next(Hair.Color, 0, Math.Max(0, Function.Call<int>(Hash._GET_NUM_HAIR_COLORS) - 1));
                Preview();
                Notify("Hair color: " + Hair.Color);
            });
            Add("Hair Highlight", "Cycle hair highlight palette.", () =>
            {
                Hair.Highlight = Next(Hair.Highlight, 0, Math.Max(0, Function.Call<int>(Hash._GET_NUM_HAIR_COLORS) - 1));
                Preview();
                Notify("Hair highlight: " + Hair.Highlight);
            });
            Add("Hair Color -", "Cycle hair color palette backwards.", () =>
            {
                int count = Math.Max(0, Function.Call<int>(Hash._GET_NUM_HAIR_COLORS) - 1);
                Hair.Color = Previous(Hair.Color, 0, count);
                Preview();
                Notify("Hair color: " + Hair.Color);
            });
            Add("Hair Highlight -", "Cycle hair highlight palette backwards.", () =>
            {
                int count = Math.Max(0, Function.Call<int>(Hash._GET_NUM_HAIR_COLORS) - 1);
                Hair.Highlight = Previous(Hair.Highlight, 0, count);
                Preview();
                Notify("Hair highlight: " + Hair.Highlight);
            });
            Add("Eye Color", "Cycle eye color palette.", () =>
            {
                Appearance.EyeColor = Next(Appearance.EyeColor, 0, 31);
                Preview();
                Notify("Eye color: " + Appearance.EyeColor);
            });
            Add("Eye Color -", "Cycle eye color palette backwards.", () =>
            {
                Appearance.EyeColor = Previous(Appearance.EyeColor, 0, 31);
                Preview();
                Notify("Eye color: " + Appearance.EyeColor);
            });
            Add("Clothing Component", "Select component ID (0-11).", () =>
            {
                _componentIndex = (_componentIndex + 1) % 12;
                Notify("Editing clothing component " + _componentIndex + ".");
            });
            Add("Clothing Drawable", "Cycle drawable for selected component.", () =>
            {
                var item = GetComponent(_componentIndex);
                int drawableCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, Game.Player.Character.Handle, _componentIndex);
                item.Drawable = Next(item.Drawable, 0, Math.Max(0, drawableCount - 1));
                int textureCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, Game.Player.Character.Handle, _componentIndex, item.Drawable);
                item.Texture = Math.Min(item.Texture, Math.Max(0, textureCount - 1));
                Preview();
                Notify("Component " + _componentIndex + " drawable: " + item.Drawable);
            });
            Add("Clothing Drawable -", "Cycle drawable for selected component backwards.", () =>
            {
                var item = GetComponent(_componentIndex);
                int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, Game.Player.Character.Handle, _componentIndex);
                item.Drawable = Previous(item.Drawable, 0, Math.Max(0, count - 1));
                int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, Game.Player.Character.Handle, _componentIndex, item.Drawable);
                item.Texture = Math.Min(item.Texture, Math.Max(0, textures - 1));
                Preview();
                Notify("Component " + _componentIndex + " drawable: " + item.Drawable);
            });
            Add("Clothing Texture", "Cycle texture for selected component.", () =>
            {
                var item = GetComponent(_componentIndex);
                int textureCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, Game.Player.Character.Handle, _componentIndex, item.Drawable);
                item.Texture = Next(item.Texture, 0, Math.Max(0, textureCount - 1));
                Preview();
                Notify("Component " + _componentIndex + " texture: " + item.Texture);
            });
            Add("Clothing Texture -", "Cycle texture for selected component backwards.", () =>
            {
                var item = GetComponent(_componentIndex);
                int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, Game.Player.Character.Handle, _componentIndex, item.Drawable);
                item.Texture = Previous(item.Texture, 0, Math.Max(0, count - 1));
                Preview();
                Notify("Component " + _componentIndex + " texture: " + item.Texture);
            });
            Add("Prop Slot", "Select prop slot (0-7).", () =>
            {
                _propIndex = (_propIndex + 1) % 8;
                Notify("Editing prop slot " + _propIndex + ".");
            });
            Add("Prop Drawable", "Cycle prop drawable; -1 clears the prop.", () =>
            {
                var item = GetProp(_propIndex);
                int drawableCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, Game.Player.Character.Handle, _propIndex);
                item.Drawable = item.Drawable >= drawableCount - 1 ? -1 : item.Drawable + 1;
                if (item.Drawable >= 0)
                {
                    int textureCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, Game.Player.Character.Handle, _propIndex, item.Drawable);
                    item.Texture = Math.Min(item.Texture, Math.Max(0, textureCount - 1));
                }
                Preview();
                Notify("Prop " + _propIndex + " drawable: " + item.Drawable);
            });
            Add("Save Character", "Save all appearance changes to this character's XML file.", SaveAndClose);
            Add("Cancel", "Close the creator without saving changes.", CloseWithoutSaving);

            _menu.AddSubMenu(_heritageMenu);
            _menu.AddSubMenu(_faceMenu);
            _menu.AddSubMenu(_hairMenu);
            _menu.AddSubMenu(_clothingMenu);
        }

        private void Add(string title, string description, Action action)
        {
            var item = new NativeItem(title, description);
            item.Activated += (sender, args) => action();

            NativeMenu destination;
            if (title.StartsWith("Heritage:", StringComparison.Ordinal))
                destination = _heritageMenu;
            else if (title.StartsWith("Face ", StringComparison.Ordinal) || title.StartsWith("Head Overlay", StringComparison.Ordinal) || title.StartsWith("Overlay ", StringComparison.Ordinal))
                destination = _faceMenu;
            else if (title.StartsWith("Hair ", StringComparison.Ordinal) || title.StartsWith("Eye ", StringComparison.Ordinal))
                destination = _hairMenu;
            else if (title.StartsWith("Clothing ", StringComparison.Ordinal) || title.StartsWith("Prop ", StringComparison.Ordinal))
                destination = _clothingMenu;
            else
                destination = _menu;

            destination.Add(item);
        }

        private CharacterAppearance Appearance => _character.Appearance;
        private CharacterHeritage Heritage => Appearance.Heritage ?? (Appearance.Heritage = new CharacterHeritage());
        private HairData Hair => Appearance.Hair ?? (Appearance.Hair = new HairData());

        private HeadOverlayData GetOverlay(int index)
        {
            if (Appearance.HeadOverlays == null || Appearance.HeadOverlays.Length != 13)
                Appearance.HeadOverlays = new HeadOverlayData[13];
            if (Appearance.HeadOverlays[index] == null)
                Appearance.HeadOverlays[index] = new HeadOverlayData { Index = index, Value = 255 };
            return Appearance.HeadOverlays[index];
        }

        private VariationData GetComponent(int index)
        {
            if (_character.Clothing.Components == null || _character.Clothing.Components.Length != 12)
                _character.Clothing.Components = new VariationData[12];
            if (_character.Clothing.Components[index] == null)
                _character.Clothing.Components[index] = new VariationData { Id = index, Drawable = -1 };
            return _character.Clothing.Components[index];
        }

        private VariationData GetProp(int index)
        {
            if (_character.Clothing.Props == null || _character.Clothing.Props.Length != 8)
                _character.Clothing.Props = new VariationData[8];
            if (_character.Clothing.Props[index] == null)
                _character.Clothing.Props[index] = new VariationData { Id = index, Drawable = -1 };
            return _character.Clothing.Props[index];
        }

        private void Preview()
        {
            if (_character != null && Game.Player.Character.Exists())
                CharacterAppearanceApplier.Apply(Game.Player.Character, _character);
        }

        private void SaveAndClose()
        {
            try
            {
                Preview();
                _service.Save(_character);
                Screen.ShowSubtitle("~g~SAFR~s~: Character appearance saved.", 3500);
                Close();
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Character creator save failed: " + ex);
                Screen.ShowSubtitle("~r~SAFR~s~: Save failed. See SAFR.log.", 4000);
            }
        }

        private void CloseWithoutSaving()
        {
            string id = _character == null ? null : _character.Id;
            if (!string.IsNullOrWhiteSpace(id) && _service.Select(id))
                CharacterAppearanceApplier.Apply(Game.Player.Character, _service.ActiveCharacter);
            Close();
            Screen.ShowSubtitle("SAFR: Unsaved appearance changes discarded.", 3000);
        }

        private void Close()
        {
            _menu.Visible = false;
            StopPreviewCamera();
            if (Game.Player.Character.Exists())
                Function.Call(Hash.FREEZE_ENTITY_POSITION, Game.Player.Character.Handle, false);
            _isOpen = false;
            _character = null;
        }

        private void StartPreviewCamera()
        {
            StopPreviewCamera();
            Ped ped = Game.Player.Character;
            Function.Call(Hash.FREEZE_ENTITY_POSITION, ped.Handle, true);
            Vector3 position = ped.Position;
            float heading = ped.Heading * (float)Math.PI / 180f;
            float forwardX = (float)Math.Sin(heading);
            float forwardY = (float)-Math.Cos(heading);
            Vector3 cameraPosition = new Vector3(
                position.X + forwardX * 2.0f,
                position.Y + forwardY * 2.0f,
                position.Z + 0.75f);

            _cameraHandle = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS,
                "DEFAULT_SCRIPTED_CAMERA",
                cameraPosition.X, cameraPosition.Y, cameraPosition.Z,
                0f, 0f, ped.Heading + 180f,
                42f, true, 2);
            Function.Call(Hash.POINT_CAM_AT_ENTITY, _cameraHandle, ped.Handle, 0f, 0f, 0.65f, true);
            Function.Call(Hash.SET_CAM_ACTIVE, _cameraHandle, true);
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, true, 500, true, false, 0);
        }

        private void StopPreviewCamera()
        {
            if (_cameraHandle != -1)
            {
                Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 300, true, false, 0);
                Function.Call(Hash.DESTROY_CAM, _cameraHandle, false);
                _cameraHandle = -1;
            }
        }

        private static int Next(int value, int min, int max)
        {
            return value >= max ? min : Math.Max(min, value + 1);
        }

        private static int Previous(int value, int min, int max)
        {
            return value <= min ? max : Math.Max(min, value - 1);
        }

        private static float NextFloat(float value, float min, float max, float step)
        {
            return value + step > max ? min : Math.Min(max, value + step);
        }

        private static float PreviousFloat(float value, float min, float max, float step)
        {
            return value - step < min ? max : Math.Max(min, value - step);
        }

        private static void Notify(string message)
        {
            Screen.ShowSubtitle("SAFR Creator: " + message, 1800);
        }
    }
}
