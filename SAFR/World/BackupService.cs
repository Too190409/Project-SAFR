using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using SAFR.Core;
using SAFR.Characters;

namespace SAFR.World
{
    internal sealed class BackupRequestResult
    {
        public string LoadoutName { get; set; }
        public string VehicleModel { get; set; }
        public int OfficersSpawned { get; set; }
    }

    internal sealed class BackupService
    {
        private readonly Random _random = new Random();
        private readonly ArmoryService _armory = new ArmoryService();

        public BackupRequestResult Request(Ped player, AgencyDefinition agency, IReadOnlyList<InventoryDefinition> inventories, IReadOnlyList<UniformDefinition> uniforms)
        {
            if (player == null || !player.Exists())
                throw new InvalidOperationException("Player ped is not available.");
            if (agency == null)
                throw new InvalidOperationException("Active agency was not found.");

            AgencyLoadoutDefinition loadout = agency.Loadouts.FirstOrDefault(x => x.RespondsAsBackup &&
                x.Vehicles.Count > 0 && x.Peds.Count > 0);
            if (loadout == null)
                throw new InvalidOperationException("The active agency has no loadout flagged RespondsAsBackup with both vehicles and peds.");

            string vehicleName = loadout.Vehicles[_random.Next(loadout.Vehicles.Count)];
            AgencyPedDefinition[] eligiblePeds = loadout.Peds.Where(x => x != null && x.Chance > 0 &&
                !string.IsNullOrWhiteSpace(x.Model)).ToArray();
            if (eligiblePeds.Length == 0)
                throw new InvalidOperationException("The backup loadout has no eligible ped models.");

            int vehicleHash = Game.GenerateHash(vehicleName);
            var vehicleModel = new Model(vehicleHash);
            if (!vehicleModel.IsInCdImage || !vehicleModel.IsValid || !vehicleModel.IsVehicle)
                throw new InvalidOperationException("Backup vehicle model '" + vehicleName + "' is not a valid GTA vehicle.");
            if (!vehicleModel.Request(10000) || !vehicleModel.IsLoaded)
                throw new InvalidOperationException("Backup vehicle model '" + vehicleName + "' could not be loaded.");

            Vector3 spawn = Function.Call<Vector3>(Hash.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS,
                player.Handle, 0f, -28f, 0f);
            Vehicle vehicle = GTA.World.CreateVehicle(vehicleModel, spawn);
            vehicleModel.MarkAsNoLongerNeeded();
            if (vehicle == null || !vehicle.Exists())
                throw new InvalidOperationException("GTA failed to create the backup vehicle.");

            vehicle.Heading = player.Heading;
            Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, vehicle.Handle);

            // The current backup vehicle implementation seats a driver and one passenger.
            // Respect the configured population bounds within that supported capacity.
            int minimumOfficers = Math.Max(1, Math.Min(2, loadout.MinimumPeds ?? 1));
            int maximumOfficers = Math.Max(minimumOfficers,
                Math.Max(1, Math.Min(2, loadout.MaximumPeds ?? 2)));
            int requestedOfficers = _random.Next(minimumOfficers, maximumOfficers + 1);

            int spawned = 0;
            Ped driver = null;
            for (int i = 0; i < requestedOfficers; i++)
            {
                AgencyPedDefinition pedDefinition = ChoosePed(eligiblePeds);
                int pedHash = Game.GenerateHash(pedDefinition.Model);
                var pedModel = new Model(pedHash);
                if (!pedModel.IsInCdImage || !pedModel.IsValid || !pedModel.IsPed ||
                    !pedModel.Request(10000) || !pedModel.IsLoaded)
                {
                    pedModel.MarkAsNoLongerNeeded();
                    SAFRLogger.Warn("Backup skipped unavailable ped model: " + pedDefinition.Model);
                    continue;
                }

                Ped officer = GTA.World.CreatePed(pedModel,
                    new Vector3(spawn.X, spawn.Y, spawn.Z + 1f), player.Heading);
                pedModel.MarkAsNoLongerNeeded();
                if (officer == null || !officer.Exists())
                    continue;

                VehicleSeat seat = spawned == 0 ? VehicleSeat.Driver : VehicleSeat.Passenger;
                officer.SetIntoVehicle(vehicle, seat);
                Function.Call(Hash.SET_PED_AS_COP, officer.Handle, true);
                Function.Call(Hash.SET_PED_KEEP_TASK, officer.Handle, true);
                // This is a newly created NPC, not the player ped; clear its ambient/default weapons
                // so the configured agency inventory is authoritative.
                Function.Call(Hash.REMOVE_ALL_PED_WEAPONS, officer.Handle, true);

                if (!string.IsNullOrWhiteSpace(pedDefinition.Outfit))
                {
                    try
                    {
                        CharacterGender gender = pedDefinition.Model.StartsWith("s_f_", StringComparison.OrdinalIgnoreCase) ||
                            pedDefinition.Model.StartsWith("mp_f_", StringComparison.OrdinalIgnoreCase)
                            ? CharacterGender.Female : CharacterGender.Male;
                        var uniformProfile = new CharacterData { Agency = agency.ScriptName, Gender = gender };
                        IReadOnlyList<UniformSelection> available = UniformCatalog.GetAvailable(uniforms, uniformProfile);
                        string outfitReference = pedDefinition.Outfit.Trim();
                        UniformSelection uniform = available.FirstOrDefault(x =>
                            string.Equals(x.OutfitScriptName + "." + x.VariationScriptName,
                                outfitReference, StringComparison.OrdinalIgnoreCase));
                        if (uniform == null && outfitReference.IndexOf('.') < 0)
                        {
                            UniformSelection[] outfitVariations = available.Where(x =>
                                string.Equals(x.OutfitScriptName, outfitReference, StringComparison.OrdinalIgnoreCase)).ToArray();
                            if (outfitVariations.Length > 0)
                                uniform = outfitVariations[_random.Next(outfitVariations.Length)];
                        }
                        if (uniform != null)
                            CharacterAppearanceApplier.ApplyClothing(officer, uniform.Clothing);
                        else
                            SAFRLogger.Warn("Backup uniform '" + outfitReference + "' was not found for agency " +
                                agency.ScriptName + " and model " + pedDefinition.Model + ".");
                    }
                    catch (Exception ex)
                    {
                        SAFRLogger.Warn("Could not apply backup uniform '" + pedDefinition.Outfit + "': " + ex.Message);
                    }
                }

                string inventoryName;
                if (!pedDefinition.Attributes.TryGetValue("inventory", out inventoryName) ||
                    string.IsNullOrWhiteSpace(inventoryName))
                    inventoryName = agency.Inventory;
                InventoryDefinition inventory = InventoryCatalog.Find(inventories, inventoryName);
                if (inventory == null && !string.IsNullOrWhiteSpace(agency.Inventory) &&
                    !string.Equals(inventoryName, agency.Inventory, StringComparison.OrdinalIgnoreCase))
                {
                    inventory = InventoryCatalog.Find(inventories, agency.Inventory);
                    if (inventory != null)
                        inventoryName = agency.Inventory;
                }
                if (inventory != null)
                {
                    try
                    {
                        _armory.Issue(officer, inventory);
                    }
                    catch (Exception ex)
                    {
                        SAFRLogger.Warn("Could not issue backup inventory '" + inventoryName +
                            "' to " + pedDefinition.Model + ": " + ex.Message);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(inventoryName))
                {
                    SAFRLogger.Warn("Backup ped inventory '" + inventoryName + "' was not found.");
                }

                if (spawned == 0)
                    driver = officer;
                spawned++;
            }

            if (driver != null && driver.Exists())
                Function.Call(Hash.TASK_VEHICLE_CHASE, driver.Handle, player.Handle);

            if (spawned == 0)
            {
                vehicle.Delete();
                throw new InvalidOperationException("No backup officers could be created from the configured ped models.");
            }

            return new BackupRequestResult
            {
                LoadoutName = loadout.Name,
                VehicleModel = vehicleName,
                OfficersSpawned = spawned
            };
        }

        private AgencyPedDefinition ChoosePed(IReadOnlyList<AgencyPedDefinition> peds)
        {
            int total = peds.Sum(x => x.Chance);
            int roll = _random.Next(1, total + 1);
            foreach (AgencyPedDefinition ped in peds)
            {
                roll -= ped.Chance;
                if (roll <= 0)
                    return ped;
            }
            return peds[peds.Count - 1];
        }
    }
}
