using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.UI;
using Screen = GTA.UI.Screen;
using LemonUI;
using LemonUI.Menus;
using SAFR.Characters;
using SAFR.Clothing;
using SAFR.Core;
using SAFR.World;

namespace SAFR
{
    public sealed class EntryPoint : Script
    {
        private readonly ObjectPool _uiPool;
        private readonly NativeMenu _mainMenu;
        private readonly NativeMenu _characterMenu;
        private readonly NativeMenu _lockerMenu;
        private readonly NativeMenu _agencyMenu;
        private readonly NativeMenu _armoryMenu;
        private readonly NativeMenu _garageMenu;
        private readonly IReadOnlyList<UniformDefinition> _uniforms;
        private readonly IReadOnlyList<InventoryDefinition> _inventories;
        private readonly ArmoryService _armory;
        private readonly GarageService _garage;
        private readonly BackupService _backup;
        private readonly CalloutService _callouts;
        private readonly CharacterService _characters;
        private readonly CharacterCreator _creator;
        private readonly DutyService _duty;
        private readonly ClothingStoreManager _clothingStores;
        private readonly WorldBlipManager _worldBlips;
        private readonly StationInteractionManager _stationInteractions;

        public EntryPoint()
        {
            Interval = 0;

            SAFRPaths.EnsureDirectories();
            _characters = new CharacterService(SAFRPaths.Characters);

            _uiPool = new ObjectPool();
            _creator = new CharacterCreator(_uiPool, _characters);
            _duty = new DutyService(_characters);
            _uniforms = UniformCatalog.Load(SAFRPaths.Data, SAFRPaths.CustomData);
            _inventories = InventoryCatalog.Load(SAFRPaths.Data, SAFRPaths.CustomData);
            _armory = new ArmoryService();
            _garage = new GarageService();
            _backup = new BackupService();
            _callouts = new CalloutService();
            _clothingStores = new ClothingStoreManager(_uiPool, _characters, _duty);
            _worldBlips = new WorldBlipManager();
            _stationInteractions = new StationInteractionManager();
            _stationInteractions.Interacted += HandleStationInteraction;
            _mainMenu = new NativeMenu("SAFR", "STANDALONE FIRST RESPONSE");
            _characterMenu = new NativeMenu("SAFR", "CHARACTER MANAGEMENT");
            _lockerMenu = new NativeMenu("SAFR", "AGENCY UNIFORMS");
            _agencyMenu = new NativeMenu("SAFR", "SELECT AGENCY");
            _armoryMenu = new NativeMenu("SAFR", "AGENCY ARMORY");
            _garageMenu = new NativeMenu("SAFR", "AGENCY GARAGE");

            var dutyItem = new NativeItem("Duty Status", "Start duty at a station or end your current shift.");
            dutyItem.Activated += (sender, args) =>
            {
                CharacterData active = _characters.ActiveCharacter;
                if (_duty.IsOnDuty && _duty.IsOnDutyFor(active))
                {
                    if (_callouts.IsActive)
                    {
                        Screen.ShowSubtitle("~r~SAFR~s~: Complete or cancel the active callout before going off duty (F8).", 4000);
                        return;
                    }

                    string result;
                    if (_duty.EndDuty(active, Game.Player.Character, out result))
                    {
                        _armory.RemoveOwnedWeapons(Game.Player.Character,
                            active.ProfileState == null ? null : active.ProfileState.Weapons);
                        Screen.ShowSubtitle("~g~SAFR~s~: " + result, 3000);
                    }
                    else
                        Screen.ShowSubtitle("~r~SAFR~s~: " + result, 3500);
                }
                else
                    Screen.ShowSubtitle("~b~SAFR~s~: Start duty at a configured station's On Duty point.", 3500);
            };

            var characterItem = new NativeItem("Characters", "Select or create one of your four characters.");
            characterItem.Activated += (sender, args) =>
            {
                _mainMenu.Visible = false;
                _characterMenu.Visible = true;
            };

            var settingsItem = new NativeItem("Settings", "Configure SAFR.");
            settingsItem.Activated += (sender, args) =>
                Screen.ShowSubtitle("~b~SAFR~s~: Settings menu is not implemented yet.", 3500);

            var armoryItem = new NativeItem("Agency Armory", "Open the active agency's inventory locker while on duty.");
            armoryItem.Activated += (sender, args) =>
            {
                _mainMenu.Visible = false;
                OpenArmory(null);
            };

            var calloutItem = new NativeItem("Start Test Callout", "Start the initial Suspicious Person callout while on duty.");
            calloutItem.Activated += (sender, args) =>
            {
                _mainMenu.Visible = false;
                StartTestCallout();
            };

            var backupItem = new NativeItem("Request Backup", "Request an agency backup unit while on duty.");
            backupItem.Activated += (sender, args) =>
            {
                _mainMenu.Visible = false;
                RequestBackup();
            };

            _mainMenu.Add(dutyItem);
            _mainMenu.Add(armoryItem);
            _mainMenu.Add(backupItem);
            _mainMenu.Add(calloutItem);
            _mainMenu.Add(characterItem);
            _mainMenu.Add(settingsItem);

            for (int slot = 0; slot < CharacterService.MaximumCharacters; slot++)
                AddCharacterSlot(slot);

            var backItem = new NativeItem("Back", "Return to the SAFR main menu.");
            backItem.Activated += (sender, args) =>
            {
                _characterMenu.Visible = false;
                _mainMenu.Visible = true;
            };
            var agencyItem = new NativeItem("Change Agency", "Assign this character to an agency loaded from LSPDFR agency XML.");
            agencyItem.Activated += (sender, args) => OpenAgencySelection();

            _characterMenu.Add(agencyItem);
            _characterMenu.Add(backItem);

            _uiPool.Add(_mainMenu);
            _uiPool.Add(_characterMenu);
            _uiPool.Add(_lockerMenu);
            _uiPool.Add(_agencyMenu);
            _uiPool.Add(_armoryMenu);
            _uiPool.Add(_garageMenu);

            Tick += OnTick;
            KeyDown += OnKeyDown;
            Aborted += OnAborted;

            SAFRLogger.Info("SAFR bootstrap initialized. Character slots: " +
                _characters.GetCharacters().Count + "/" + CharacterService.MaximumCharacters);
        }

        private void AddCharacterSlot(int slotIndex)
        {
            int capturedSlot = slotIndex;
            var item = new NativeItem(
                "Character Slot " + (slotIndex + 1),
                "Select the character in this slot, or create a character if the slot is empty.");

            item.Activated += (sender, args) => HandleCharacterSlot(capturedSlot);
            _characterMenu.Add(item);
        }

        private void HandleCharacterSlot(int slotIndex)
        {
            if (_duty.IsOnDuty)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Go off duty before switching characters.", 3500);
                return;
            }

            var saved = _characters.GetCharacters();

            if (slotIndex < saved.Count)
            {
                CharacterData selected = saved[slotIndex];
                if (_characters.Select(selected.Id))
                {
                    Screen.ShowSubtitle("~b~SAFR~s~: Selected " + selected.DisplayName, 2500);
                    SAFRLogger.Info("Active character changed to " + selected.DisplayName);
                    _characterMenu.Visible = false;
                    _creator.Open(selected);
                }
                return;
            }

            if (saved.Count >= CharacterService.MaximumCharacters)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: All four character slots are occupied.", 3500);
                return;
            }

            CreateCharacter();
        }

        private void CreateCharacter()
        {
            if (_duty.IsOnDuty)
                return;

            Screen.ShowSubtitle("Enter the character's first name.", 2500);
            string firstName = Game.GetUserInput();
            if (string.IsNullOrWhiteSpace(firstName))
                return;

            Screen.ShowSubtitle("Enter the character's last name.", 2500);
            string lastName = Game.GetUserInput();
            if (string.IsNullOrWhiteSpace(lastName))
                return;

            Screen.ShowSubtitle("Enter gender: M for male or F for female.", 2500);
            string genderInput = Game.GetUserInput("M");
            if (string.IsNullOrWhiteSpace(genderInput))
                return;

            CharacterGender gender;
            if (genderInput.Trim().Equals("F", StringComparison.OrdinalIgnoreCase) ||
                genderInput.Trim().Equals("FEMALE", StringComparison.OrdinalIgnoreCase))
                gender = CharacterGender.Female;
            else if (genderInput.Trim().Equals("M", StringComparison.OrdinalIgnoreCase) ||
                     genderInput.Trim().Equals("MALE", StringComparison.OrdinalIgnoreCase))
                gender = CharacterGender.Male;
            else
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Gender must be M or F.", 3500);
                return;
            }

            try
            {
                CharacterData created = _characters.Create(firstName, lastName, gender);
                _characters.Select(created.Id);
                _characterMenu.Visible = false;
                Screen.ShowSubtitle("~g~SAFR~s~: Created " + created.DisplayName, 2500);
                _creator.Open(created);
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Character creation failed: " + ex);
                Screen.ShowSubtitle("~r~SAFR~s~: Could not create character. Check SAFR.log.", 4000);
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            bool uiBlocked = _creator.IsOpen || _mainMenu.Visible || _characterMenu.Visible || _lockerMenu.Visible ||
                _agencyMenu.Visible || _armoryMenu.Visible || _garageMenu.Visible || _clothingStores.IsOpen;
            _clothingStores.Update(_creator.IsOpen || _mainMenu.Visible || _characterMenu.Visible ||
                _lockerMenu.Visible || _agencyMenu.Visible || _armoryMenu.Visible || _garageMenu.Visible);
            _stationInteractions.Update(uiBlocked);
            _callouts.Update(Game.Player.Character);
            _uiPool.Process();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (_creator.IsOpen)
                return;

            if (e.KeyCode == Keys.F10)
            {
                if (_lockerMenu.Visible)
                {
                    _lockerMenu.Visible = false;
                    return;
                }
                if (_agencyMenu.Visible)
                {
                    _agencyMenu.Visible = false;
                    return;
                }
                if (_armoryMenu.Visible)
                {
                    _armoryMenu.Visible = false;
                    return;
                }
                if (_garageMenu.Visible)
                {
                    _garageMenu.Visible = false;
                    return;
                }

                if (_clothingStores.IsOpen)
                    return;

                if (_characterMenu.Visible)
                {
                    _characterMenu.Visible = false;
                    _mainMenu.Visible = true;
                }
                else
                {
                    _mainMenu.Visible = !_mainMenu.Visible;
                }
                return;
            }

            if (_mainMenu.Visible || _characterMenu.Visible || _lockerMenu.Visible || _agencyMenu.Visible ||
                _armoryMenu.Visible || _garageMenu.Visible)
                return;

            if (e.KeyCode == Keys.F9)
            {
                RequestBackup();
                return;
            }

            if (e.KeyCode == Keys.F7)
            {
                StartTestCallout();
                return;
            }

            if (_callouts.HandleKeyDown(Game.Player.Character, e.KeyCode))
                return;

            if (_stationInteractions.HandleKeyDown(e))
                return;

            _clothingStores.HandleKeyDown(e);
        }

        private void HandleStationInteraction(AgencyStationBlip station, StationInteractionType type)
        {
            if (station == null)
                return;

            switch (type)
            {
                case StationInteractionType.OnDuty:
                    if (_duty.IsOnDutyFor(_characters.ActiveCharacter))
                    {
                        if (_callouts.IsActive)
                        {
                            Screen.ShowSubtitle("~r~SAFR~s~: Complete or cancel the active callout before going off duty (F8).", 4000);
                            return;
                        }

                        string offDutyMessage;
                        CharacterData active = _characters.ActiveCharacter;
                        bool ended = _duty.EndDuty(active, Game.Player.Character, out offDutyMessage);
                        if (ended)
                            _armory.RemoveOwnedWeapons(Game.Player.Character,
                                active.ProfileState == null ? null : active.ProfileState.Weapons);
                        Screen.ShowSubtitle((ended ? "~g~SAFR~s~: " : "~r~SAFR~s~: ") + offDutyMessage, 3500);
                        return;
                    }

                    if (_duty.IsOnDuty)
                    {
                        Screen.ShowSubtitle("~r~SAFR~s~: Another character is already on duty.", 3500);
                        return;
                    }

                    if (_characters.ActiveCharacter == null)
                    {
                        Screen.ShowSubtitle("~r~SAFR~s~: Select a character before starting duty.", 3500);
                        return;
                    }

                    string onDutyMessage;
                    bool started = _duty.StartDuty(_characters.ActiveCharacter, Game.Player.Character, out onDutyMessage);
                    Screen.ShowSubtitle((started ? "~g~SAFR~s~: " : "~r~SAFR~s~: ") + onDutyMessage, 3500);
                    if (started)
                        IssueDutyInventory(_characters.ActiveCharacter);
                    return;
                case StationInteractionType.Locker:
                    OpenUniformLocker(station);
                    return;
                case StationInteractionType.Armory:
                    OpenArmory(station);
                    return;
                case StationInteractionType.Garage:
                    OpenGarage(station);
                    return;
                default:
                    return;
            }
        }

        private void StartTestCallout()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null || !_duty.IsOnDutyFor(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Go on duty before accepting a callout.", 3500);
                return;
            }

            if (_callouts.IsActive)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: A callout is already active.", 3500);
                return;
            }

            try
            {
                _callouts.StartSuspiciousPerson(Game.Player.Character);
                Screen.ShowSubtitle("~g~SAFR DISPATCH~s~: Call received — Suspicious Person. Check the map.", 5000);
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not start test callout: " + ex);
                Screen.ShowSubtitle("~r~SAFR~s~: Could not start callout. Check SAFR.log.", 4000);
            }
        }

        private void RequestBackup()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null || !_duty.IsOnDutyFor(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Go on duty before requesting backup.", 3500);
                return;
            }

            AgencyDefinition agency = LspdfrStationCatalog.Agencies.FirstOrDefault(x =>
                string.Equals(x.ScriptName, character.Agency, StringComparison.OrdinalIgnoreCase));
            if (agency == null)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: The active character has no valid agency assigned.", 3500);
                return;
            }

            try
            {
                BackupRequestResult result = _backup.Request(Game.Player.Character, agency, _inventories, _uniforms);
                Screen.ShowSubtitle("~g~SAFR~s~: Backup dispatched — " + result.OfficersSpawned +
                    " officer(s), " + result.VehicleModel + ".", 4500);
                SAFRLogger.Info("Backup dispatched for " + character.DisplayName + ": " +
                    result.LoadoutName + " / " + result.VehicleModel + " / " + result.OfficersSpawned + " officers.");
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Backup request failed: " + ex);
                Screen.ShowSubtitle("~r~SAFR~s~: " + ex.Message, 4500);
            }
        }

        private void IssueDutyInventory(CharacterData character)
        {
            if (character == null)
                return;

            string inventoryName = character.ProfileState == null ? null : character.ProfileState.InventoryPreset;
            InventoryDefinition inventory = InventoryCatalog.Find(_inventories, inventoryName);
            if (inventory == null)
            {
                AgencyDefinition agency = LspdfrStationCatalog.Agencies.FirstOrDefault(x =>
                    string.Equals(x.ScriptName, character.Agency, StringComparison.OrdinalIgnoreCase));
                inventory = InventoryCatalog.Find(_inventories, agency == null ? null : agency.Inventory);
            }

            if (inventory == null)
            {
                SAFRLogger.Warn("No configured inventory found for agency " + character.Agency + ".");
                return;
            }

            try
            {
                ArmoryResult result = _armory.Issue(Game.Player.Character, inventory,
                    character.ProfileState == null ? null : character.ProfileState.Weapons);
                if (character.ProfileState == null)
                    character.ProfileState = new CharacterProfileState();
                character.ProfileState.InventoryPreset = inventory.ScriptName;
                character.ProfileState.Weapons = result.OwnedWeapons;
                _characters.Save(character);
                Screen.ShowSubtitle("~g~SAFR~s~: Duty loadout issued: " + inventory.Name + ".", 3000);
                SAFRLogger.Info("Issued duty inventory " + inventory.ScriptName + " to " + character.DisplayName +
                    " (weapons: " + result.WeaponsIssued + ", components: " + result.ComponentsIssued + ").");
            }
            catch (Exception ex)
            {
                SAFRLogger.Error("Could not issue duty inventory: " + ex);
                Screen.ShowSubtitle("~r~SAFR~s~: Duty started, but the weapon loadout could not be issued.", 4000);
            }
        }

        private void OpenArmory(AgencyStationBlip station)
        {
            _mainMenu.Visible = false;
            CharacterData character = _characters.ActiveCharacter;
            if (character == null || !_duty.IsOnDutyFor(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Select a character and go on duty before using the armory.", 3500);
                return;
            }

            _armoryMenu.Clear();
            _armoryMenu.Name = (station == null ? "AGENCY" : station.Name).ToUpperInvariant();
            AgencyDefinition agency = LspdfrStationCatalog.Agencies.FirstOrDefault(x =>
                string.Equals(x.ScriptName, character.Agency, StringComparison.OrdinalIgnoreCase));
            string assignedInventory = agency == null ? null : agency.Inventory;
            _armoryMenu.Description = "Choose an LSPDFR inventory for " + character.DisplayName +
                (string.IsNullOrWhiteSpace(assignedInventory) ? "." : ". Agency default: " + assignedInventory + ".");

            if (_inventories.Count == 0)
            {
                _armoryMenu.Add(new NativeItem("No inventories found", "Check LSPDFR/data/inventory.xml and custom/inventory*.xml."));
            }
            else
            {
                foreach (InventoryDefinition definition in _inventories)
                {
                    InventoryDefinition selected = definition;
                    bool isAgencyDefault = string.Equals(selected.ScriptName, assignedInventory, StringComparison.OrdinalIgnoreCase);
                    var item = new NativeItem(selected.Name + (isAgencyDefault ? "  [AGENCY]" : string.Empty),
                        selected.Weapons.Count + " weapon entries; armor " + selected.Armor +
                        ". ScriptName: " + selected.ScriptName);
                    item.Activated += (sender, args) =>
                    {
                        try
                        {
                            ArmoryResult result = _armory.Issue(Game.Player.Character, selected,
                                character.ProfileState == null ? null : character.ProfileState.Weapons);
                            if (character.ProfileState == null)
                                character.ProfileState = new CharacterProfileState();
                            character.ProfileState.InventoryPreset = selected.ScriptName;
                            character.ProfileState.Weapons = result.OwnedWeapons;
                            _characters.Save(character);
                            Screen.ShowSubtitle("~g~SAFR~s~: Issued " + selected.Name + " (" +
                                result.WeaponsIssued + " weapons, " + result.ComponentsIssued +
                                " attachments, " + result.ArmorIssued + " armor).", 4000);
                        }
                        catch (Exception ex)
                        {
                            SAFRLogger.Error("Armory issue failed: " + ex);
                            Screen.ShowSubtitle("~r~SAFR~s~: Could not issue inventory. Check SAFR.log.", 4000);
                        }
                        _armoryMenu.Visible = false;
                    };
                    _armoryMenu.Add(item);
                }
            }

            var back = new NativeItem("Back", "Close the agency armory.");
            back.Activated += (sender, args) => _armoryMenu.Visible = false;
            _armoryMenu.Add(back);
            _armoryMenu.Visible = true;
        }

        private void OpenGarage(AgencyStationBlip station)
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null || !_duty.IsOnDutyFor(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Select a character and go on duty before using the garage.", 3500);
                return;
            }

            AgencyDefinition agency = LspdfrStationCatalog.Agencies.FirstOrDefault(x =>
                string.Equals(x.ScriptName, character.Agency, StringComparison.OrdinalIgnoreCase));
            _garageMenu.Clear();
            _garageMenu.Name = (station == null ? "AGENCY" : station.Name).ToUpperInvariant();
            _garageMenu.Description = "Spawn an agency vehicle at this station's configured garage point.";

            var vehicles = agency == null
                ? new List<string>()
                : agency.Loadouts.SelectMany(x => x.Vehicles).Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

            if (vehicles.Count == 0)
            {
                _garageMenu.Add(new NativeItem("No vehicles configured", "Check the active agency Loadout/Vehicles entries in agency.xml or custom agency XML."));
            }
            else
            {
                foreach (string vehicleName in vehicles)
                {
                    string selectedVehicle = vehicleName;
                    var item = new NativeItem(selectedVehicle, "Spawn " + selectedVehicle + " at " + station.Name + ".");
                    item.Activated += (sender, args) =>
                    {
                        try
                        {
                            Vehicle vehicle = _garage.SpawnVehicle(Game.Player.Character, station, selectedVehicle);
                            Screen.ShowSubtitle("~g~SAFR~s~: Spawned " + selectedVehicle + ".", 3000);
                            _garageMenu.Visible = false;
                        }
                        catch (Exception ex)
                        {
                            SAFRLogger.Error("Garage spawn failed: " + ex);
                            Screen.ShowSubtitle("~r~SAFR~s~: " + ex.Message, 4000);
                        }
                    };
                    _garageMenu.Add(item);
                }
            }

            var back = new NativeItem("Back", "Close the agency garage.");
            back.Activated += (sender, args) => _garageMenu.Visible = false;
            _garageMenu.Add(back);
            _garageMenu.Visible = true;
        }

        private void OpenAgencySelection()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Select a character first.", 3000);
                return;
            }
            if (_duty.IsOnDuty)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Go off duty before changing agency.", 3000);
                return;
            }

            _agencyMenu.Clear();
            _agencyMenu.Description = "Choose the agency assigned to " + character.DisplayName + ".";
            IReadOnlyList<AgencyDefinition> agencies = LspdfrStationCatalog.Agencies;
            if (agencies.Count == 0)
            {
                _agencyMenu.Add(new NativeItem("No agencies found", "Add agency XML files to scripts/SAFR/Data or Data/Custom."));
            }
            else
            {
                foreach (AgencyDefinition definition in agencies)
                {
                    AgencyDefinition selected = definition;
                    var item = new NativeItem(selected.Name,
                        "Set agency: " + selected.ScriptName + (string.IsNullOrWhiteSpace(selected.ShortName) ? string.Empty : " (" + selected.ShortName + ")"));
                    item.Activated += (sender, args) =>
                    {
                        try
                        {
                            bool agencyChanged = !string.Equals(character.Agency, selected.ScriptName, StringComparison.OrdinalIgnoreCase);
                            character.Agency = selected.ScriptName;
                            if (agencyChanged)
                                character.DutyUniform = null;
                            _characters.Save(character);
                            Screen.ShowSubtitle("~g~SAFR~s~: Agency set to " + selected.Name + ".", 3500);
                            _agencyMenu.Visible = false;
                            _characterMenu.Visible = true;
                        }
                        catch (Exception ex)
                        {
                            SAFRLogger.Error("Could not change character agency: " + ex);
                            Screen.ShowSubtitle("~r~SAFR~s~: Could not save agency. Check SAFR.log.", 3500);
                        }
                    };
                    _agencyMenu.Add(item);
                }
            }

            var back = new NativeItem("Back", "Return to character management.");
            back.Activated += (sender, args) => { _agencyMenu.Visible = false; _characterMenu.Visible = true; };
            _agencyMenu.Add(back);
            _characterMenu.Visible = false;
            _agencyMenu.Visible = true;
        }

        private void OpenUniformLocker(AgencyStationBlip station)
        {
            CharacterData character = _characters.ActiveCharacter;
            if (character == null)
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Select a character before using the locker.", 3500);
                return;
            }
            if (!_duty.IsOnDutyFor(character))
            {
                Screen.ShowSubtitle("~r~SAFR~s~: Go on duty before changing into an agency uniform.", 3500);
                return;
            }

            IReadOnlyList<UniformSelection> available = UniformCatalog.GetAvailable(_uniforms, character);
            _lockerMenu.Clear();
            _lockerMenu.Name = (station == null ? "AGENCY" : station.Name).ToUpperInvariant();
            _lockerMenu.Description = "Select an available uniform for " + character.DisplayName + ".";

            if (available.Count == 0)
            {
                var empty = new NativeItem("No uniforms found", "Add LSPDFR outfits XML to scripts/SAFR/Data/Custom.");
                _lockerMenu.Add(empty);
            }
            else
            {
                foreach (UniformSelection selection in available)
                {
                    UniformSelection selected = selection;
                    var item = new NativeItem(selected.DisplayName,
                        "Apply and save this " + character.Gender.ToString().ToLowerInvariant() + " duty uniform.");
                    item.Activated += (sender, args) =>
                    {
                        string result;
                        bool applied = _duty.ApplyUniform(character, Game.Player.Character, selected.Clothing, out result);
                        Screen.ShowSubtitle((applied ? "~g~SAFR~s~: " : "~r~SAFR~s~: ") + result, 3500);
                        _lockerMenu.Visible = false;
                    };
                    _lockerMenu.Add(item);
                }
            }

            var back = new NativeItem("Back", "Close the agency uniform locker.");
            back.Activated += (sender, args) => _lockerMenu.Visible = false;
            _lockerMenu.Add(back);
            _lockerMenu.Visible = true;
        }

        private void OnAborted(object sender, EventArgs e)
        {
            _clothingStores.Shutdown();
            _callouts.Shutdown();
            CharacterData active = _characters.ActiveCharacter;
            bool wasOnDuty = _duty.IsOnDutyFor(active);
            _duty.Shutdown();
            if (wasOnDuty)
                _armory.RemoveOwnedWeapons(Game.Player.Character,
                    active.ProfileState == null ? null : active.ProfileState.Weapons);
            _stationInteractions.Shutdown();
            _worldBlips.Shutdown();
            _creator.Shutdown();
            _uiPool.HideAll();
            SAFRLogger.Info("SAFR script aborted.");
        }
    }
}
