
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

            switch (itemDefinition.itemType)
            {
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

                    // Swap the player's currently equipped weapon.
                    successful = player.EquipWeapon(itemDefinition.weapon);

                    break;

                default:

                    if (player.Inventory == null)
                        return false;

                    successful = player.Inventory.TryAddItem(itemDefinition);

                    break;
            }

            if (!successful)
                return false;

            Debug.Log($"Successfully interacted with {itemDefinition.itemName}!");

            // Do not destroy the pickup.
            return true;
        }
    }
}
