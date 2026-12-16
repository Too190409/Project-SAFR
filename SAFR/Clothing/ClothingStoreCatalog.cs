using System.Collections.Generic;
using GTA.Math;

namespace SAFR.Clothing
{
    internal sealed class ClothingStoreLocation
    {
        public string Name { get; private set; }
        public Vector3 Position { get; private set; }

        public ClothingStoreLocation(string name, float x, float y, float z)
        {
            Name = name;
            Position = new Vector3(x, y, z);
        }
    }

    internal static class ClothingStoreCatalog
    {
        // Vanilla GTA V clothing shop floor positions. These are interaction
        // points, not door coordinates; the manager applies a small interaction radius.
        public static readonly IReadOnlyList<ClothingStoreLocation> All =
            new List<ClothingStoreLocation>
            {
                new ClothingStoreLocation("Ponsonbys - Rockford Hills", -705.50f, -149.22f, 37.42f),
                new ClothingStoreLocation("Ponsonbys - Burton", -168.73f, -301.41f, 39.73f),
                new ClothingStoreLocation("Ponsonbys - Morningwood", -1445.86f, -240.78f, 49.82f),
                new ClothingStoreLocation("Suburban - Del Perro", -1192.61f, -768.40f, 17.32f),
                new ClothingStoreLocation("Suburban - Harmony", 615.35f, 2762.72f, 42.09f),
                new ClothingStoreLocation("Suburban - Alta", 124.82f, -224.36f, 54.56f),
                new ClothingStoreLocation("Suburban - Chumash", -3171.32f, 1043.56f, 20.86f),
                new ClothingStoreLocation("Binco - Textile City", 425.91f, -801.03f, 29.49f),
                new ClothingStoreLocation("Binco - Vespucci Canals", -827.39f, -1075.93f, 11.33f),
                new ClothingStoreLocation("Discount Store - Strawberry", 75.39f, -1398.28f, 29.38f),
                new ClothingStoreLocation("Discount Store - Grapeseed", 1693.20f, 4828.11f, 42.07f),
                new ClothingStoreLocation("Discount Store - Paleto Bay", 9.22f, 6515.74f, 31.88f),
                new ClothingStoreLocation("Discount Store - Grand Senora", 1191.61f, 2710.91f, 38.22f),
                new ClothingStoreLocation("Discount Store - Zancudo River", -1105.52f, 2707.79f, 19.11f)
            };
    }
}
