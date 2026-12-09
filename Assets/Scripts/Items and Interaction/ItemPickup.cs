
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
            if (itemDefinition == null)
                return "";

            return "Collect Item";
        }

        public bool Interact(DungeonPlayer player)
        {
            Debug.Log($"Attempting to collect item: {gameObject.name}");

            // Check player.
            if (player == null)
            {
                Debug.LogError("Pickup failed: DungeonPlayer is missing.");
                return false;
            }

            // Check item definition.
            if (itemDefinition == null)
            {
                Debug.LogError("Pickup failed: ItemDefinition is missing.", this);
                return false;
            }

            // Get inventory.
            PlayerInventory inventory = player.Inventory;

            if (inventory == null)
            {
                Debug.LogError("Pickup failed: PlayerInventory is missing.");
                return false;
            }

            Debug.Log($"Adding {itemDefinition.itemName} to inventory.");

            // Attempt to add item.
            if (!inventory.TryAddItem(itemDefinition))
            {
                Debug.LogWarning(
                    $"Could not collect {itemDefinition.itemName}."
                );

                return false;
            }

            Debug.Log($"Successfully collected {itemDefinition.itemName}!");

            // Remove pickup from world.
            Destroy(gameObject);

            return true;
        }
    }
}
