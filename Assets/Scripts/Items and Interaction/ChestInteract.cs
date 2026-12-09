
using UnityEngine;

namespace DungeonGame
{
    public class ChestInteract : MonoBehaviour, IInteractable
    {
        [Header("Chest Settings")]
        [SerializeField] private bool requiresKey = true;
        [SerializeField] private bool opened;

        [Header("Loot Prefabs")]
        [SerializeField] private GameObject[] possibleItemPrefabs;

        [Header("Drop Points")]
        [SerializeField] private Transform[] dropPoints = new Transform[3];

        public bool IsOpened => opened;

        public string GetInteractionPrompt(DungeonPlayer player)
        {
            if (opened)
                return "";

            return "Open Chest";
        }

        public bool Interact(DungeonPlayer player)
        {
            if (opened || player == null)
                return false;

            PlayerInventory inventory = player.Inventory;

            if (inventory == null)
                return false;

            // Check loot configuration.
            if (possibleItemPrefabs == null ||
                possibleItemPrefabs.Length == 0 ||
                dropPoints == null ||
                dropPoints.Length == 0)
            {
                Debug.LogWarning("Chest loot is not configured.");
                return false;
            }

            foreach (Transform point in dropPoints)
            {
                if (point == null)
                {
                    Debug.LogWarning("A chest drop point is missing.");
                    return false;
                }
            }

            // Check for a key if required.
            if (requiresKey && !inventory.TryUseKey())
            {
                Debug.Log("You need a key to open this chest.");
                return false;
            }

            opened = true;

            SpawnLoot();

            Debug.Log("Chest opened!");

            return true;
        }

        private void SpawnLoot()
        {
            foreach (Transform point in dropPoints)
            {
                GameObject selectedPrefab =
                    possibleItemPrefabs[
                        Random.Range(0, possibleItemPrefabs.Length)
                    ];

                if (selectedPrefab == null)
                    continue;

                Instantiate(
                    selectedPrefab,
                    point.position,
                    point.rotation
                );
            }
        }
    }
}
