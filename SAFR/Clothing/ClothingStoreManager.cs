using System;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Native;
using GTA.UI;
using Screen = GTA.UI.Screen;
using LemonUI;
using LemonUI.Menus;
using SAFR.Characters;
using SAFR.Core;

namespace SAFR.Clothing
{
    internal sealed class ClothingStoreManager
    {
        private readonly float _interactionRadius;
        private readonly int _componentPurchasePrice;
        private readonly int _propPurchasePrice;

        private static readonly string[] ComponentNames =
        {
            "Face", "Mask", "Hair", "Arms", "Legs", "Bags",
            "Shoes", "Accessories", "Undershirt", "Armor", "Decals", "Top"
        };

        private static readonly string[] PropNames =
        {
            "Hats", "Glasses", "Earrings", "Prop Slot 3",
            "Prop Slot 4", "Prop Slot 5", "Watches", "Bracelets"
        };

        private readonly ObjectPool _pool;
        private readonly CharacterService _characters;
        private readonly DutyService _duty;
        private readonly OutfitService _outfits;
        private readonly NativeMenu _storeMenu;
        private readonly NativeMenu _editorMenu;
        private readonly NativeMenu _clothingMenu;
        private readonly NativeMenu _propsMenu;
        private readonly NativeMenu _presetMenu;
        private readonly NativeMenu _presetActionMenu;
        private OutfitPreset _selectedPreset;
        private ClothingStoreLocation _nearbyStore;
        private CharacterClothing _originalClothing;
        private int _componentIndex = 11;
        private int _propIndex;
        private int _lastPromptTick;
        private int _lastStoreScanTick;
        private bool _editorOpen;
        private int _previewCameraHandle = -1;
        private bool _returnToStoreAfterPresetSelection;
        private bool _returnToPresetList;

        public ClothingStoreManager(ObjectPool pool, CharacterService characters, DutyService duty)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _characters = characters ?? throw new ArgumentNullException(nameof(characters));
            _duty = duty ?? throw new ArgumentNullException(nameof(duty));
            _outfits = new OutfitService(characters);
            _interactionRadius = Math.Max(0.5f, Math.Min(10f, SAFRConfiguration.GetFloat("Clothing", "InteractionRadius", 2.0f)));
            _componentPurchasePrice = Math.Max(0, SAFRConfiguration.GetInt("Clothing", "ComponentPrice", 50));
            _propPurchasePrice = Math.Max(0, SAFRConfiguration.GetInt("Clothing", "PropPrice", 25));

            _storeMenu = new NativeMenu("SAFR", "CLOTHING STORE", "Choose what you want to do.");
            _editorMenu = new NativeMenu("SAFR", "BUY CLOTHING", "Preview your look before purchase.");
            _clothingMenu = new NativeMenu("SAFR", "CLOTHING", "Browse component variations.");
            _propsMenu = new NativeMenu("SAFR", "PROPS & ACCESSORIES", "Browse wearable accessories.");
            _presetMenu = new NativeMenu("SAFR", "OUTFIT PRESETS", "Select a saved outfit.");
            _presetActionMenu = new NativeMenu("SAFR", "OUTFIT OPTIONS", "Wear or update this saved outfit.");
            BuildStoreMenu();
            BuildEditorMenu();
            _pool.Add(_storeMenu);
            _pool.Add(_editorMenu);
            _pool.Add(_clothingMenu);
            _pool.Add(_propsMenu);
            _pool.Add(_presetMenu);
            _pool.Add(_presetActionMenu);
        }

        public bool IsOpen => _storeMenu.Visible || _editorMenu.Visible || _clothingMenu.Visible || _propsMenu.Visible || _presetMenu.Visible || _presetActionMenu.Visible;

        public void Update(bool characterCreatorOpen)
        {
            if (_editorOpen && !_editorMenu.Visible && !_clothingMenu.Visible && !_propsMenu.Visible)
                CancelPurchase();

            if (_returnToPresetList && !_presetActionMenu.Visible && !_presetMenu.Visible && !_storeMenu.Visible)
            {
                _returnToPresetList = false;
                _returnToStoreAfterPresetSelection = true;
                _presetMenu.Visible = true;
            }

            if (!_presetMenu.Visible && !_presetActionMenu.Visible && !_storeMenu.Visible && !_editorOpen && _returnToStoreAfterPresetSelection)
            {
                _returnToStoreAfterPresetSelection = false;
                _storeMenu.Visible = true;
            }

            if (characterCreatorOpen || Game.IsPaused || _editorOpen || IsOpen)
                return;

            CharacterData character = _characters.ActiveCharacter;
            Ped player = Game.Player.Character;
            if (character == null || player == null || !player.Exists())
            {
                _nearbyStore = null;
                return;
            }

            int now = Environment.TickCount;
            if (unchecked(now - _lastStoreScanTick) >= 250)
            {
                var playerPosition = player.Position;
                _nearbyStore = null;
                float nearestDistance = _interactionRadius;
                foreach (var store in ClothingStoreCatalog.All)
                {
                    float distance = store.Position.DistanceTo(playerPosition);
                    if (distance <= nearestDistance)
                    {
                        nearestDistance = distance;
                        _nearbyStore = store;
                    }
                }
                _lastStoreScanTick = now;
            }

            if (_nearbyStore != null)
            {
                if (unchecked(now - _lastPromptTick) >= 1000)
                {
                    Screen.ShowSubtitle("Press ~INPUT_CONTEXT~ to browse ~b~" + _nearbyStore.Name + "~s~.", 1100);
                    _lastPromptTick = now;
                }
            }
        }

        public void HandleKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode != Keys.E || Game.IsPaused || _editorOpen)
                return;

            if (_storeMenu.Visible)
            {
                _storeMenu.Visible = false;
                return;
            }

            if (_editorMenu.Visible || _clothingMenu.Visible || _propsMenu.Visible || _presetMenu.Visible || _presetActionMenu.Visible)
                return;

            if (_nearbyStore == null)
                return;

            if (_characters.ActiveCharacter == null)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Select a character before using clothing stores.", 3000);
                return;
            }

            _storeMenu.Name = _nearbyStore.Name.ToUpperInvariant();
            Notify("Welcome to " + _nearbyStore.Name + ". Balance: $" + _characters.ActiveCharacter.Cash);
            _storeMenu.Visible = true;
            SAFRLogger.Info("Opened clothing store: " + _nearbyStore.Name);
        }

        public void Shutdown()
        {
            _storeMenu.Visible = false;
            _editorMenu.Visible = false;
            _clothingMenu.Visible = false;
            _propsMenu.Visible = false;
            _presetMenu.Visible = false;
            _presetActionMenu.Visible = false;
            _returnToStoreAfterPresetSelection = false;
            _returnToPresetList = false;

            if (_editorOpen && _originalClothing != null)
                _outfits.Apply(Game.Player.Character, _originalClothing);

            StopPreviewCamera();
            _editorOpen = false;
            _nearbyStore = null;
        }

        private void BuildStoreMenu()
        {
            AddStoreAction("Buy Clothing", "Browse and purchase clothing and props.", BeginPurchase);
            AddStoreAction("Save Clothing", "Save your current outfit as a named preset.", SaveCurrentPreset);
            AddStoreAction("Delete Clothing", "Delete one of your saved outfit presets.", () => OpenPresetSelection(false));
            AddStoreAction("Update Clothing", "Wear a saved preset or replace it with your current purchased outfit.", () => OpenPresetSelection(true));
        }

        private void AddStoreAction(string title, string description, Action action)
        {
            var item = new NativeItem(title, description);
            item.Activated += (sender, args) => action();
            _storeMenu.Add(item);
        }

        private void BuildEditorMenu()
        {
            for (int i = 0; i < ComponentNames.Length; i++)
            {
                int component = i;
                var categoryMenu = new NativeMenu("SAFR", ComponentNames[component].ToUpperInvariant(),
                    "Browse " + ComponentNames[component].ToLowerInvariant() + " variations.");
                AddEditorAction(categoryMenu, "Previous Style", "Preview the previous clothing drawable.", () =>
                {
                    _componentIndex = component;
                    ChangeComponentDrawable(-1);
                });
                AddEditorAction(categoryMenu, "Next Style", "Preview the next clothing drawable.", () =>
                {
                    _componentIndex = component;
                    ChangeComponentDrawable(1);
                });
                AddEditorAction(categoryMenu, "Previous Texture", "Preview the previous texture variation.", () =>
                {
                    _componentIndex = component;
                    ChangeComponentTexture(-1);
                });
                AddEditorAction(categoryMenu, "Next Texture", "Preview the next texture variation.", () =>
                {
                    _componentIndex = component;
                    ChangeComponentTexture(1);
                });
                AddEditorAction(categoryMenu, "Reset Component", "Set this component to drawable 0, texture 0.", () =>
                {
                    _componentIndex = component;
                    Function.Call(Hash.SET_PED_COMPONENT_VARIATION, Game.Player.Character.Handle, component, 0, 0, 0);
                    Notify(ComponentNames[component] + " reset to default.");
                });
                _clothingMenu.AddSubMenu(categoryMenu);
                _pool.Add(categoryMenu);
            }

            for (int i = 0; i < PropNames.Length; i++)
            {
                int prop = i;
                var propMenu = new NativeMenu("SAFR", PropNames[prop].ToUpperInvariant(),
                    "Browse " + PropNames[prop].ToLowerInvariant() + " variations.");
                AddEditorAction(propMenu, "Remove Accessory", "Remove this accessory from your character.", () =>
                {
                    _propIndex = prop;
                    Function.Call(Hash.CLEAR_PED_PROP, Game.Player.Character.Handle, prop);
                    Notify(PropNames[prop] + " removed.");
                });
                AddEditorAction(propMenu, "Previous Style", "Preview the previous accessory drawable.", () =>
                {
                    _propIndex = prop;
                    ChangePropDrawable(-1);
                });
                AddEditorAction(propMenu, "Next Style", "Preview the next accessory drawable.", () =>
                {
                    _propIndex = prop;
                    ChangePropDrawable(1);
                });
                AddEditorAction(propMenu, "Previous Texture", "Preview the previous texture variation.", () =>
                {
                    _propIndex = prop;
                    ChangePropTexture(-1);
                });
                AddEditorAction(propMenu, "Next Texture", "Preview the next texture variation.", () =>
                {
                    _propIndex = prop;
                    ChangePropTexture(1);
                });
                _propsMenu.AddSubMenu(propMenu);
                _pool.Add(propMenu);
            }

            _editorMenu.AddSubMenu(_clothingMenu);
            _editorMenu.AddSubMenu(_propsMenu);
            AddEditorAction(_editorMenu, "Purchase Outfit", "Pay for the current preview and keep it on your character.", PurchaseCurrentOutfit);
            AddEditorAction(_editorMenu, "Cancel", "Discard the preview and restore your previous outfit.", CancelPurchase);
        }

        private void AddEditorAction(NativeMenu menu, string title, string description, Action action)
        {
            var item = new NativeItem(title, description);
            item.Activated += (sender, args) => action();
            menu.Add(item);
        }

        private void BeginPurchase()
        {
            Ped player = Game.Player.Character;
            if (_characters.ActiveCharacter == null || player == null || !player.Exists())
            {
                Notify("Select an active character before using the clothing editor.");
                return;
            }

            _originalClothing = _outfits.CaptureCurrent(player);
            _componentIndex = 11;
            _propIndex = 0;
            _editorOpen = true;
            _storeMenu.Visible = false;
            _editorMenu.Visible = true;
            StartPreviewCamera();
            Notify("Preview clothing. Purchase to keep changes, or Cancel to restore.");
        }

        private void ChangeComponentDrawable(int direction)
        {
            Ped ped = Game.Player.Character;
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_DRAWABLE_VARIATIONS, ped.Handle, _componentIndex);
            if (count <= 0)
                return;

            int current = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped.Handle, _componentIndex);
            int next = Wrap(current + direction, count);
            int textureCount = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped.Handle, _componentIndex, next);
            int texture = textureCount <= 0 ? 0 : Math.Min(Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped.Handle, _componentIndex), textureCount - 1);
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, _componentIndex, next, texture, 0);
            Notify(ComponentNames[_componentIndex] + ": " + next + " / texture " + texture);
        }

        private void ChangeComponentTexture(int direction)
        {
            Ped ped = Game.Player.Character;
            int drawable = Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, ped.Handle, _componentIndex);
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_TEXTURE_VARIATIONS, ped.Handle, _componentIndex, drawable);
            if (count <= 0)
                return;

            int current = Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, ped.Handle, _componentIndex);
            int next = Wrap(current + direction, count);
            Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped.Handle, _componentIndex, drawable, next, 0);
            Notify(ComponentNames[_componentIndex] + " texture: " + next);
        }

        private void ChangePropDrawable(int direction)
        {
            Ped ped = Game.Player.Character;
            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped.Handle, _propIndex);
            int current = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped.Handle, _propIndex);
            int next = current + direction;

            if (next < -1)
                next = count - 1;
            if (next >= count)
                next = -1;

            if (next < 0)
                Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, _propIndex);
            else
            {
                int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped.Handle, _propIndex, next);
                Function.Call(Hash.SET_PED_PROP_INDEX, ped.Handle, _propIndex, next, 0, true);
                if (textures <= 0)
                    Function.Call(Hash.CLEAR_PED_PROP, ped.Handle, _propIndex);
            }

            Notify("Prop " + _propIndex + ": " + next);
        }

        private void ChangePropTexture(int direction)
        {
            Ped ped = Game.Player.Character;
            int drawable = Function.Call<int>(Hash.GET_PED_PROP_INDEX, ped.Handle, _propIndex);
            if (drawable < 0)
                return;

            int count = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped.Handle, _propIndex, drawable);
            if (count <= 0)
                return;

            int current = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, ped.Handle, _propIndex);
            int next = Wrap(current + direction, count);
            Function.Call(Hash.SET_PED_PROP_INDEX, ped.Handle, _propIndex, drawable, next, true);
            Notify("Prop texture: " + next);
        }

        private void PurchaseCurrentOutfit()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null)
                return;

            CharacterClothing current = _outfits.CaptureCurrent(Game.Player.Character);
            int price = CalculatePurchasePrice(_originalClothing, current);
            if (price < 0)
            {
                Notify("No clothing changes to purchase.");
                return;
            }

            if (character.Cash < price)
            {
                Notify("Not enough SAFR cash. Cost: $" + price + ", balance: $" + character.Cash);
                return;
            }

            bool onDuty = _duty.IsOnDutyFor(character);
            CharacterClothing previousSavedClothing = DutyProfileState.Clone(DutyProfileState.GetOutfit(character, onDuty));
            int previousCash = character.Cash;
            int previousHairDrawable = character.Appearance != null && character.Appearance.Hair != null ? character.Appearance.Hair.Drawable : 0;
            int previousHairTexture = character.Appearance != null && character.Appearance.Hair != null ? character.Appearance.Hair.Texture : 0;
            try
            {
                character.Cash -= price;
                DutyProfileState.SetOutfit(character, onDuty, current);
                if (!onDuty && character.Appearance == null)
                    character.Appearance = new CharacterAppearance();
                if (!onDuty)
                {
                    if (character.Appearance.Hair == null)
                        character.Appearance.Hair = new HairData();
                    character.Appearance.Hair.Drawable = current.Components[2].Drawable;
                    character.Appearance.Hair.Texture = current.Components[2].Texture;
                }
                _characters.Save(character);
                _originalClothing = null;
                _editorOpen = false;
                _editorMenu.Visible = false;
                StopPreviewCamera();
                Notify("Purchase complete: $" + price + ". Remaining balance: $" + character.Cash);
                SAFRLogger.Info("Purchased clothing for " + character.DisplayName + ". Cost: " + price + ". Balance: " + character.Cash);
            }
            catch (Exception ex)
            {
                character.Cash = previousCash;
                DutyProfileState.SetOutfit(character, onDuty, previousSavedClothing);
                if (character.Appearance != null && character.Appearance.Hair != null)
                {
                    character.Appearance.Hair.Drawable = previousHairDrawable;
                    character.Appearance.Hair.Texture = previousHairTexture;
                }
                _outfits.Apply(Game.Player.Character, _originalClothing);
                SAFRLogger.Error("Clothing purchase failed: " + ex);
                Notify("Purchase failed. Previous outfit restored. Check SAFR.log.");
            }
        }

        private int CalculatePurchasePrice(CharacterClothing original, CharacterClothing current)
        {
            int changedComponents = 0;
            int changedProps = 0;
            for (int i = 0; i < 12; i++)
            {
                VariationData before = original != null && original.Components != null && i < original.Components.Length ? original.Components[i] : null;
                VariationData after = current != null && current.Components != null && i < current.Components.Length ? current.Components[i] : null;
                if (before == null || after == null || before.Drawable != after.Drawable || before.Texture != after.Texture)
                    changedComponents++;
            }

            for (int i = 0; i < 8; i++)
            {
                VariationData before = original != null && original.Props != null && i < original.Props.Length ? original.Props[i] : null;
                VariationData after = current != null && current.Props != null && i < current.Props.Length ? current.Props[i] : null;
                if (before == null || after == null || before.Drawable != after.Drawable || before.Texture != after.Texture)
                    changedProps++;
            }

            if (changedComponents == 0 && changedProps == 0)
                return -1;
            return changedComponents * _componentPurchasePrice + changedProps * _propPurchasePrice;
        }

        private void CancelPurchase()
        {
            if (_originalClothing != null)
                _outfits.Apply(Game.Player.Character, _originalClothing);

            _originalClothing = null;
            _editorOpen = false;
            _editorMenu.Visible = false;
            StopPreviewCamera();
            _storeMenu.Visible = true;
            Notify("Purchase cancelled. Previous outfit restored.");
        }

        private void StartPreviewCamera()
        {
            StopPreviewCamera();

            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return;

            Function.Call(Hash.FREEZE_ENTITY_POSITION, ped.Handle, true);
            float heading = ped.Heading * (float)Math.PI / 180f;
            float forwardX = (float)Math.Sin(heading);
            float forwardY = (float)-Math.Cos(heading);
            var cameraPosition = new GTA.Math.Vector3(
                ped.Position.X + forwardX * 2.0f,
                ped.Position.Y + forwardY * 2.0f,
                ped.Position.Z + 0.75f);

            _previewCameraHandle = Function.Call<int>(Hash.CREATE_CAM_WITH_PARAMS,
                "DEFAULT_SCRIPTED_CAMERA",
                cameraPosition.X, cameraPosition.Y, cameraPosition.Z,
                0f, 0f, ped.Heading + 180f,
                42f, true, 2);
            Function.Call(Hash.POINT_CAM_AT_ENTITY, _previewCameraHandle, ped.Handle, 0f, 0f, 0.65f, true);
            Function.Call(Hash.SET_CAM_ACTIVE, _previewCameraHandle, true);
            Function.Call(Hash.RENDER_SCRIPT_CAMS, true, true, 400, true, false, 0);
        }

        private void StopPreviewCamera()
        {
            if (_previewCameraHandle != -1)
            {
                Function.Call(Hash.RENDER_SCRIPT_CAMS, false, true, 300, true, false, 0);
                Function.Call(Hash.DESTROY_CAM, _previewCameraHandle, false);
                _previewCameraHandle = -1;
            }

            Ped ped = Game.Player.Character;
            if (ped != null && ped.Exists())
                Function.Call(Hash.FREEZE_ENTITY_POSITION, ped.Handle, false);
        }

        private void SaveCurrentPreset()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null)
                return;

            CharacterClothing current = _outfits.CaptureCurrent(Game.Player.Character);
            if (!ClothingMatches(DutyProfileState.GetOutfit(character, _duty.IsOnDutyFor(character)), current))
            {
                Notify("Buy your clothing changes before saving an outfit preset.");
                return;
            }

            Screen.ShowSubtitle("Enter a name for this outfit preset.", 2500);
            string name = Game.GetUserInput("Outfit name");
            if (string.IsNullOrWhiteSpace(name))
                return;

            try
            {
                var preset = _outfits.SavePreset(character, name, current);
                Notify("Saved outfit: " + preset.Name);
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not save outfit preset: " + ex);
                Notify(ex.Message);
            }
        }

        private void OpenPresetSelection(bool update)
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null || character.OutfitPresets == null || character.OutfitPresets.Count == 0)
            {
                Notify("You have no saved outfit presets.");
                return;
            }

            _presetMenu.Clear();
            _presetMenu.Name = update ? "UPDATE CLOTHING" : "DELETE CLOTHING";
            _presetMenu.Description = update
                ? "Choose a saved preset to wear or update."
                : "Choose the preset you want to delete.";

            foreach (var preset in character.OutfitPresets.ToList())
            {
                OutfitPreset selected = preset;
                var item = new NativeItem(selected.Name, update ? "Choose how to use this saved preset." : "Delete this saved outfit preset.");
                item.Activated += (sender, args) =>
                {
                    if (update)
                    {
                        OpenPresetActions(character, selected);
                        return;
                    }
                    else
                    {
                        Screen.ShowSubtitle("Type DELETE to confirm removing " + selected.Name + ".", 3000);
                        string confirmation = Game.GetUserInput("DELETE");
                        if (string.Equals(confirmation, "DELETE", StringComparison.OrdinalIgnoreCase) &&
                            _outfits.DeletePreset(character, selected.Id))
                            Notify("Deleted outfit: " + selected.Name);
                        else
                            Notify("Delete cancelled.");
                    }

                    _presetMenu.Visible = false;
                    _returnToPresetList = false;
                    _returnToStoreAfterPresetSelection = false;
                    _storeMenu.Visible = true;
                };
                _presetMenu.Add(item);
            }

            _storeMenu.Visible = false;
            _returnToStoreAfterPresetSelection = true;
            _presetMenu.Visible = true;
        }

        private void OpenPresetActions(CharacterData character, OutfitPreset preset)
        {
            _selectedPreset = preset;
            _presetActionMenu.Clear();
            _presetActionMenu.Name = preset.Name.ToUpperInvariant();
            _presetActionMenu.Description = "Choose whether to wear this preset or replace it with your current purchased outfit.";

            var wear = new NativeItem("Wear Outfit", "Apply this saved outfit to your character.");
            wear.Activated += (sender, args) =>
            {
                try
                {
                    _outfits.Apply(Game.Player.Character, _selectedPreset.Clothing);
                    bool onDuty = _duty.IsOnDutyFor(character);
                    DutyProfileState.SetOutfit(character, onDuty, _selectedPreset.Clothing);
                    if (!onDuty)
                    {
                        if (character.Appearance == null)
                            character.Appearance = new CharacterAppearance();
                        if (character.Appearance.Hair == null)
                            character.Appearance.Hair = new HairData();
                        character.Appearance.Hair.Drawable = character.Clothing.Components[2].Drawable;
                        character.Appearance.Hair.Texture = character.Clothing.Components[2].Texture;
                    }
                    _characters.Save(character);
                    Notify("Wearing outfit: " + _selectedPreset.Name);
                }
                catch (Exception ex)
                {
                    SAFRLogger.Error("Could not apply saved outfit: " + ex);
                    Notify("Could not wear outfit. Check SAFR.log.");
                }
                ClosePresetActions();
            };
            _presetActionMenu.Add(wear);

            var update = new NativeItem("Update From Current Outfit", "Replace this preset with the outfit you purchased most recently.");
            update.Activated += (sender, args) =>
            {
                try
                {
                    CharacterClothing current = _outfits.CaptureCurrent(Game.Player.Character);
                    if (!ClothingMatches(DutyProfileState.GetOutfit(character, _duty.IsOnDutyFor(character)), current))
                    {
                        Notify("Buy your clothing changes before updating a saved preset.");
                        return;
                    }
                    _outfits.UpdatePreset(character, _selectedPreset.Id, current);
                    Notify("Updated outfit preset: " + _selectedPreset.Name);
                    ClosePresetActions();
                }
                catch (Exception ex)
                {
                    SAFRLogger.Error("Could not update outfit preset: " + ex);
                    Notify("Update failed. Check SAFR.log.");
                }
            };
            _presetActionMenu.Add(update);

            _presetMenu.Visible = false;
            _returnToStoreAfterPresetSelection = false;
            _returnToPresetList = true;
            _presetActionMenu.Visible = true;
        }

        private void ClosePresetActions()
        {
            _presetActionMenu.Visible = false;
            _presetMenu.Visible = false;
            _returnToPresetList = false;
            _returnToStoreAfterPresetSelection = false;
            _selectedPreset = null;
            _storeMenu.Visible = true;
        }

        private static bool ClothingMatches(CharacterClothing left, CharacterClothing right)
        {
            if (left == null || right == null)
                return false;

            for (int i = 0; i < 12; i++)
            {
                VariationData a = left.Components != null && i < left.Components.Length ? left.Components[i] : null;
                VariationData b = right.Components != null && i < right.Components.Length ? right.Components[i] : null;
                if (a == null || b == null || a.Drawable != b.Drawable || a.Texture != b.Texture)
                    return false;
            }

            for (int i = 0; i < 8; i++)
            {
                VariationData a = left.Props != null && i < left.Props.Length ? left.Props[i] : null;
                VariationData b = right.Props != null && i < right.Props.Length ? right.Props[i] : null;
                if (a == null || b == null || a.Drawable != b.Drawable || a.Texture != b.Texture)
                    return false;
            }

            return true;
        }
        private static int Wrap(int value, int count)
        {
            if (count <= 0)
                return 0;
            return ((value % count) + count) % count;
        }

        private static void Notify(string message)
        {
            Screen.ShowSubtitle("~b~SAFR Clothing~s~: " + message, 2500);
        }
    }
}
