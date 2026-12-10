
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(Collider))]
    public class ItemPickup : MonoBehaviour, IInteractable
    {
        [Header("Item Data")]
        [SerializeField] private ItemDefinition itemDefinition;

        public ItemDefinition Item => itemDefinition;

        public string GetInteractionPrompt(DungeonPlayer player)
        {
            if (itemDefinition == null || player == null)
                return "";

            switch (itemDefinition.itemType)
            {
                case InventoryItemType.WarriorWeapon:
                case InventoryItemType.WizardWeapon:
                    return "Swap Weapon";

                default:
                    return "Collect Item";
            }
        }

        public bool Interact(DungeonPlayer player)
        {
            if (player == null || itemDefinition == null)
                return false;

            bool successful;
            bool destroyPickup = false;

            switch (itemDefinition.itemType)
            {
                // Weapons stay in the world.
                case InventoryItemType.WarriorWeapon:
                case InventoryItemType.WizardWeapon:

                    if (itemDefinition.weapon == null)
                    {
                        Debug.LogError(
                            $"{itemDefinition.itemName} has no WeaponDefinition.",
                            this
                        );

                        return false;
                    }

                    successful = player.EquipWeapon(itemDefinition.weapon);
                    break;

                // Consumables and keys are collected and removed.
                case InventoryItemType.HealthPotion:
                case InventoryItemType.ManaPotion:
                case InventoryItemType.Key:
                case InventoryItemType.ReviveCrystal:

                    if (player.Inventory == null)
                        return false;

                    successful = player.Inventory.TryAddItem(itemDefinition);
                    destroyPickup = true;
                    break;

                default:
                    Debug.LogWarning(
                        $"Unsupported item type: {itemDefinition.itemType}",
                        this
                    );

                    return false;
            }

            if (!successful)
                return false;

            Debug.Log(
                $"Successfully collected/equipped {itemDefinition.itemName}!"
            );

            if (destroyPickup)
                Destroy(gameObject);

            return true;
        }
    }
}
