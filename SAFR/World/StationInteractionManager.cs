using System;
using System.Collections.Generic;
using System.Windows.Forms;
using GTA;
using Screen = GTA.UI.Screen;
using SAFR.Core;

namespace SAFR.World
{
    internal enum StationInteractionType
    {
        OnDuty,
        Locker,
        Armory,
        Garage
    }

    internal sealed class StationInteractionTarget
    {
        public AgencyStationBlip Station { get; set; }
        public StationInteractionType Type { get; set; }
        public StationVector Position { get; set; }
        public string DisplayName { get; set; }
        public float DistanceSquared { get; set; }
    }

    internal sealed class StationInteractionManager
    {
        private readonly IReadOnlyList<AgencyStationBlip> _stations;
        private readonly float _interactionRadius;
        private StationInteractionTarget _currentTarget;
        private bool _disposed;

        public event Action<AgencyStationBlip, StationInteractionType> Interacted;

        public StationInteractionManager()
        {
            _stations = LspdfrStationCatalog.Load();
            float configuredRadius = SAFRConfiguration.GetFloat("Stations", "InteractionRadius",
                SAFRConfiguration.GetFloat("Clothing", "InteractionRadius", 2.0f));
            _interactionRadius = Math.Max(0.75f, Math.Min(25.0f, configuredRadius));

            SAFRLogger.Info("Loaded " + _stations.Count + " station definitions for interaction points.");
        }

        public void Update(bool uiBlocked)
        {
            if (_disposed || uiBlocked || Game.IsPaused)
            {
                _currentTarget = null;
                return;
            }

            Ped player = Game.Player.Character;
            if (player == null || !player.Exists())
            {
                _currentTarget = null;
                return;
            }

            float x = player.Position.X;
            float y = player.Position.Y;
            float z = player.Position.Z;
            float radiusSquared = _interactionRadius * _interactionRadius;
            StationInteractionTarget nearest = null;

            foreach (AgencyStationBlip station in _stations)
            {
                Consider(ref nearest, station, StationInteractionType.OnDuty,
                    station.Position, "Go On Duty", x, y, z, radiusSquared);
                Consider(ref nearest, station, StationInteractionType.Locker,
                    station.LockerPosition, "Open Locker Room", x, y, z, radiusSquared);
                Consider(ref nearest, station, StationInteractionType.Armory,
                    station.ArmoryPosition, "Open Armory", x, y, z, radiusSquared);
                StationVector garagePosition = station.GarageSpawnPosition?.Position ??
                    station.GaragePosition?.Position;
                Consider(ref nearest, station, StationInteractionType.Garage,
                    garagePosition, "Open Garage", x, y, z, radiusSquared);
            }

            _currentTarget = nearest;
            if (_currentTarget != null)
                Screen.ShowHelpTextThisFrame("Press ~INPUT_CONTEXT~ to " + _currentTarget.DisplayName + ".");
        }

        private static void Consider(
            ref StationInteractionTarget nearest,
            AgencyStationBlip station,
            StationInteractionType type,
            StationVector position,
            string displayName,
            float playerX,
            float playerY,
            float playerZ,
            float radiusSquared)
        {
            if (position == null)
                return;

            float dx = playerX - position.X;
            float dy = playerY - position.Y;
            float dz = playerZ - position.Z;
            float distanceSquared = dx * dx + dy * dy + dz * dz;
            if (distanceSquared > radiusSquared ||
                (nearest != null && distanceSquared >= nearest.DistanceSquared))
                return;

            nearest = new StationInteractionTarget
            {
                Station = station,
                Type = type,
                Position = position,
                DisplayName = displayName,
                DistanceSquared = distanceSquared
            };
        }

        public bool HandleKeyDown(KeyEventArgs args)
        {
            if (_disposed || Game.IsPaused || args == null || args.KeyCode != Keys.E || _currentTarget == null)
                return false;

            Ped player = Game.Player.Character;
            if (player == null || !player.Exists() || _currentTarget.Station == null || _currentTarget.Position == null)
            {
                _currentTarget = null;
                return false;
            }

            // Revalidate at key-down time so a stale proximity target cannot fire
            // after the player has moved or the game has paused between ticks.
            float dx = player.Position.X - _currentTarget.Position.X;
            float dy = player.Position.Y - _currentTarget.Position.Y;
            float dz = player.Position.Z - _currentTarget.Position.Z;
            if (dx * dx + dy * dy + dz * dz > _interactionRadius * _interactionRadius)
            {
                _currentTarget = null;
                return false;
            }

            args.Handled = true;
            Action<AgencyStationBlip, StationInteractionType> handler = Interacted;
            if (handler != null)
                handler(_currentTarget.Station, _currentTarget.Type);

            return true;
        }

        public void Shutdown()
        {
            if (_disposed)
                return;

            _currentTarget = null;
            Interacted = null;
            _disposed = true;
        }
    }
}
