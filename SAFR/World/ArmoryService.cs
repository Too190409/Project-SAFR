using System;
using System.Linq;
using System.Collections.Generic;
using SAFR.Characters;
using GTA;
using GTA.Native;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class ArmoryResult
    {
        public int WeaponsIssued { get; set; }
        public int ComponentsIssued { get; set; }
        public int ArmorIssued { get; set; }
        public List<OwnedWeaponData> OwnedWeapons { get; set; } = new List<OwnedWeaponData>();
    }

    internal sealed class ArmoryService
    {
        private readonly Random _random = new Random();

        public void RemoveOwnedWeapons(Ped ped, IEnumerable<OwnedWeaponData> ownedWeapons)
        {
            if (ped == null || !ped.Exists() || ownedWeapons == null)
                return;

            foreach (OwnedWeaponData owned in ownedWeapons.Where(x => x != null &&
                !string.IsNullOrWhiteSpace(x.WeaponHash)))
            {
                int weaponHash = Game.GenerateHash(owned.WeaponHash);
                Function.Call(Hash.REMOVE_WEAPON_FROM_PED, ped.Handle, weaponHash);
            }
        }

        public ArmoryResult Issue(Ped ped, InventoryDefinition inventory)
        {
            return Issue(ped, inventory, null);
        }

        public ArmoryResult Issue(Ped ped, InventoryDefinition inventory, IEnumerable<OwnedWeaponData> previouslyIssuedWeapons)
        {
            if (ped == null || !ped.Exists())
                throw new InvalidOperationException("Player ped is not available.");
            if (inventory == null)
                throw new InvalidOperationException("The selected agency inventory was not found.");

            var result = new ArmoryResult();
            // Only remove weapons previously issued by SAFR. The player ped occupies
            // Story Mode's protagonist slot, so clearing every weapon would damage
            // the player's unrelated Story Mode weapon inventory.
            RemoveOwnedWeapons(ped, previouslyIssuedWeapons);

            foreach (InventoryWeaponDefinition weapon in inventory.Weapons)
            {
                if (weapon.Chance <= 0 || (weapon.Chance < 100 && _random.Next(1, 101) > weapon.Chance))
                    continue;

                int weaponHash = Game.GenerateHash(weapon.Model);
                if (!Function.Call<bool>(Hash.IS_WEAPON_VALID, weaponHash))
                {
                    SAFRLogger.Warn("Armory skipped invalid weapon model: " + weapon.Model);
                    continue;
                }

                Function.Call(Hash.GIVE_WEAPON_TO_PED, ped.Handle, weaponHash, 120, false, !weapon.IsStunWeapon);
                result.WeaponsIssued++;
                foreach (OwnedWeaponData existing in result.OwnedWeapons)
                    existing.Equipped = false;
                result.OwnedWeapons.Add(new OwnedWeaponData
                {
                    WeaponHash = weapon.Model,
                    Ammo = 120,
                    Equipped = !weapon.IsStunWeapon
                });

                foreach (string component in weapon.Components)
                {
                    int componentHash = Game.GenerateHash(component);
                    if (!Function.Call<bool>(Hash.DOES_WEAPON_TAKE_WEAPON_COMPONENT, weaponHash, componentHash))
                    {
                        SAFRLogger.Warn("Armory skipped incompatible component " + component + " for " + weapon.Model);
                        continue;
                    }

                    Function.Call(Hash.GIVE_WEAPON_COMPONENT_TO_PED, ped.Handle, weaponHash, componentHash);
                    result.ComponentsIssued++;
                }
            }

            Function.Call(Hash.SET_PED_ARMOUR, ped.Handle, inventory.Armor);
            result.ArmorIssued = inventory.Armor;
            return result;
        }
    }
}
