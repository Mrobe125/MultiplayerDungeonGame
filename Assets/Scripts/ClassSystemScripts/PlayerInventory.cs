
using System.Collections.Generic;
using UnityEngine;

namespace DungeonGame
{
    public class PlayerInventory : MonoBehaviour
    {
        [Header("Weapons")]
        [SerializeField]
        private List<WeaponDefinition> weapons =
            new List<WeaponDefinition>();

        [Header("Consumables")]
        [SerializeField, Min(0)] private int healthPotions;
        [SerializeField, Min(0)] private int manaPotions;
        [SerializeField, Min(0)] private int keys;
        [SerializeField, Min(0)] private int reviveCrystals;

        private DungeonPlayer player;

        public IReadOnlyList<WeaponDefinition> Weapons => weapons;

        public int HealthPotions => healthPotions;
        public int ManaPotions => manaPotions;
        public int Keys => keys;
        public int ReviveCrystals => reviveCrystals;

        private void Awake()
        {
            player = GetComponent<DungeonPlayer>();
        }

        public bool TryAddItem(ItemDefinition item)
        {
            if (item == null)
            {
                Debug.LogError("Inventory: ItemDefinition is null.");
                return false;
            }

            if (player == null)
            {
                player = GetComponent<DungeonPlayer>();

                if (player == null)
                {
                    Debug.LogError("Inventory: DungeonPlayer component not found.");
                    return false;
                }
            }

            switch (item.itemType)
            {
                case InventoryItemType.WarriorWeapon:
                case InventoryItemType.WizardWeapon:

                    if (item.weapon == null)
                    {
                        Debug.LogError($"Inventory: {item.itemName} has no WeaponDefinition.");
                        return false;
                    }

                    if (item.weapon.requiredClass != player.Class)
                    {
                        Debug.LogWarning(
                            $"Cannot collect {item.itemName}. " +
                            $"Required class: {item.weapon.requiredClass}. " +
                            $"Player class: {player.Class}."
                        );

                        return false;
                    }

                    AddWeapon(item.weapon);
                    break;

                case InventoryItemType.HealthPotion:
                    healthPotions += item.amount;
                    break;

                case InventoryItemType.ManaPotion:
                    manaPotions += item.amount;
                    break;

                case InventoryItemType.Key:
                    keys += item.amount;
                    break;

                case InventoryItemType.ReviveCrystal:
                    reviveCrystals += item.amount;
                    break;

                default:
                    Debug.LogError($"Unknown item type: {item.itemType}");
                    return false;
            }

            Debug.Log(
                $"Inventory updated: {item.itemName} | " +
                $"HP Potions: {healthPotions} | " +
                $"MP Potions: {manaPotions} | " +
                $"Keys: {keys} | " +
                $"Revive Crystals: {reviveCrystals} | " +
                $"Weapons: {weapons.Count}"
            );

            return true;
        }

        public void AddWeapon(WeaponDefinition weapon)
        {
            if (weapon != null && !weapons.Contains(weapon))
                weapons.Add(weapon);
        }

        public bool RemoveWeapon(WeaponDefinition weapon)
        {
            return weapon != null && weapons.Remove(weapon);
        }

        public bool TryUseHealthPotion()
        {
            if (healthPotions <= 0) return false;

            healthPotions--;
            return true;
        }

        public bool TryUseManaPotion()
        {
            if (manaPotions <= 0) return false;

            manaPotions--;
            return true;
        }

        public bool TryUseKey()
        {
            if (keys <= 0) return false;

            keys--;
            return true;
        }

        public bool TryUseReviveCrystal()
        {
            if (reviveCrystals <= 0) return false;

            reviveCrystals--;
            return true;
        }
    }
}
