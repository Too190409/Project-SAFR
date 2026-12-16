using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using SAFR.Core;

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

        public BackupRequestResult Request(Ped player, AgencyDefinition agency, IReadOnlyList<InventoryDefinition> inventories)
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
            AgencyPedDefinition[] eligiblePeds = loadout.Peds.Where(x => x.Chance > 0).ToArray();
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

            int requestedOfficers = loadout.MinimumPeds.HasValue
                ? Math.Max(1, Math.Min(2, loadout.MinimumPeds.Value))
                : 2;
            if (loadout.MaximumPeds.HasValue)
                requestedOfficers = Math.Min(requestedOfficers, Math.Max(1, loadout.MaximumPeds.Value));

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

                string inventoryName;
                if (!pedDefinition.Attributes.TryGetValue("inventory", out inventoryName) ||
                    string.IsNullOrWhiteSpace(inventoryName))
                    inventoryName = agency.Inventory;
                InventoryDefinition inventory = InventoryCatalog.Find(inventories, inventoryName);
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
