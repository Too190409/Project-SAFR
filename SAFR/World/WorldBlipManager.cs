using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using SAFR.Clothing;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class WorldBlipManager
    {
        private const int ClothingSprite = 73;
        private const int AgencySprite = 60;
        private const int ClothingColour = 47;
        private const int AgencyColour = 3;

        private readonly List<int> _handles = new List<int>();
        private bool _disposed;

        public WorldBlipManager()
        {
            CreateClothingBlips();
            CreateAgencyBlips();
        }

        private void CreateClothingBlips()
        {
            foreach (var store in ClothingStoreCatalog.All)
                AddBlip(store.Position.X, store.Position.Y, store.Position.Z,
                    store.Name, ClothingSprite, ClothingColour);
        }

        private void CreateAgencyBlips()
        {
            foreach (AgencyStationBlip station in LspdfrStationCatalog.Load())
            {
                if (station.Position == null)
                    continue;

                AddBlip(station.Position.X, station.Position.Y, station.Position.Z,
                    station.Label, AgencySprite, AgencyColour);
            }
        }

        private void AddBlip(float x, float y, float z, string label, int sprite, int colour)
        {
            if (_disposed || float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) ||
                float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
            {
                SAFRLogger.Warn("Skipping map blip with invalid coordinates: " + (label ?? "SAFR Location"));
                return;
            }

            int handle = 0;
            try
            {
                handle = Function.Call<int>((Hash)0x5A039BB0BCA604B6, x, y, z);
                if (handle == 0)
                {
                    SAFRLogger.Warn("Could not create map blip: " + label);
                    return;
                }

                Function.Call((Hash)0xDF735600A4696DAF, handle, sprite);
                Function.Call((Hash)0x03D7FB09E75D6B7E, handle, colour);
                Function.Call((Hash)0xBE8BE4FE60E27B72, handle, true);
                Function.Call((Hash)0xF9113A30DE5C6670, "STRING");
                Function.Call((Hash)0x6C188BE134E074AA, label ?? "SAFR Location");
                Function.Call((Hash)0xBC38B49BCB83BC9B, handle);
                _handles.Add(handle);
            }
            catch (Exception ex)
            {
                // A single native failure must not prevent other station/store blips
                // or abort SAFR script initialization.
                if (handle != 0)
                {
                    try
                    {
                        if (Function.Call<bool>((Hash)0xA6DB27D19ECBB7DA, handle))
                            Function.Call((Hash)0x86A652570E5F25DD, handle);
                    }
                    catch { }
                }

                SAFRLogger.Error("Could not finish map blip '" + (label ?? "SAFR Location") + "': " + ex.Message);
            }
        }

        public void Shutdown()
        {
            if (_disposed)
                return;

            foreach (int handle in _handles)
            {
                if (Function.Call<bool>((Hash)0xA6DB27D19ECBB7DA, handle))
                    Function.Call((Hash)0x86A652570E5F25DD, handle);
            }

            _handles.Clear();
            _disposed = true;
        }
    }
}
