using System;
using GTA;
using GTA.Math;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class GarageService
    {
        public Vehicle SpawnVehicle(Ped player, AgencyStationBlip station, string vehicleName)
        {
            if (player == null || !player.Exists())
                throw new InvalidOperationException("Player ped is not available.");
            if (station == null)
                throw new InvalidOperationException("Station data is not available.");
            if (string.IsNullOrWhiteSpace(vehicleName))
                throw new InvalidOperationException("Vehicle model is empty.");

            StationSpawnPoint spawn = station.GarageSpawnPosition ?? station.GaragePosition;
            if (spawn == null || spawn.Position == null)
                throw new InvalidOperationException("This station has no GarageSpawnPosition or GaragePosition configured.");

            int modelHash = Game.GenerateHash(vehicleName.Trim());
            var model = new Model(modelHash);
            if (!model.IsInCdImage || !model.IsValid || !model.IsVehicle)
                throw new InvalidOperationException("Vehicle model '" + vehicleName + "' is not a valid GTA vehicle.");

            if (!model.Request(10000) || !model.IsLoaded)
                throw new InvalidOperationException("Vehicle model '" + vehicleName + "' could not be loaded.");

            Vehicle vehicle = GTA.World.CreateVehicle(model, new Vector3(
                spawn.Position.X, spawn.Position.Y, spawn.Position.Z));
            model.MarkAsNoLongerNeeded();

            if (vehicle == null || !vehicle.Exists())
                throw new InvalidOperationException("GTA failed to create the selected vehicle.");

            if (spawn.Heading.HasValue)
                vehicle.Heading = spawn.Heading.Value;

            player.SetIntoVehicle(vehicle, VehicleSeat.Driver);
            SAFRLogger.Info("Spawned agency vehicle " + vehicleName + " at station " + station.ScriptName + ".");
            return vehicle;
        }
    }
}
