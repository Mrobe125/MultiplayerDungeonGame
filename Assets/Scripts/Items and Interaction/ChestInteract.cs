
using UnityEngine;

namespace DungeonGame
{
    public class ChestInteract : MonoBehaviour
    {
        [Header("Chest Settings")]
        [SerializeField] private bool requiresKey = true;
        [SerializeField] private bool opened;

        [Header("Loot")]
        [SerializeField] private ItemPickup pickupPrefab;
        [SerializeField] private ItemDefinition[] possibleDrops;

        [Header("Drop Points")]
        [SerializeField] private Transform[] dropPoints = new Transform[3];

        public bool IsOpened => opened;

        public bool Interact(DungeonPlayer player)
        {
            if (opened || player == null)
                return false;

            PlayerInventory inventory =
                player.GetComponent<PlayerInventory>();

            if (inventory == null)
                return false;

            if (requiresKey && !inventory.TryUseKey())
            {
                Debug.Log("You need a key to open this chest.");
                return false;
            }

            if (pickupPrefab == null || possibleDrops == null ||
                possibleDrops.Length == 0)
            {
                Debug.LogWarning("Chest has no loot configured.");
                return false;
            }

            opened = true;

            SpawnLoot();

            Debug.Log($"{name} opened!");
            return true;
        }

        private void SpawnLoot()
        {
            foreach (Transform point in dropPoints)
            {
                if (point == null)
                    continue;

                ItemDefinition selectedItem =
                    possibleDrops[Random.Range(0, possibleDrops.Length)];

                if (selectedItem == null)
                    continue;

                ItemPickup pickup = Instantiate(
                    pickupPrefab,
                    point.position,
                    point.rotation
                );

                pickup.Initialize(selectedItem);
            }
        }
    }
}
