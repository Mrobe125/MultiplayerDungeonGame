
using UnityEngine;

namespace DungeonGame
{
    public class EnemyDeathDrop : MonoBehaviour
    {
        [Header("Drop Settings")]
        [SerializeField] private ItemPickup pickupPrefab;
        [SerializeField] private Transform dropPoint;

        [Header("Possible Drops")]
        [SerializeField] private ItemDefinition[] possibleDrops;

        [Header("Drop Chance")]
        [Range(0f, 1f)]
        [SerializeField] private float dropChance = 0.5f;

        private bool hasDropped;

        public void DropItem()
        {
            if (hasDropped)
                return;

            hasDropped = true;

            if (pickupPrefab == null ||
                possibleDrops == null ||
                possibleDrops.Length == 0)
                return;

            if (Random.value > dropChance)
                return;

            ItemDefinition selectedItem =
                possibleDrops[Random.Range(0, possibleDrops.Length)];

            if (selectedItem == null)
                return;

            Vector3 spawnPosition = dropPoint != null
                ? dropPoint.position
                : transform.position;

            ItemPickup pickup = Instantiate(
                pickupPrefab,
                spawnPosition,
                Quaternion.identity
            );

            pickup.Initialize(selectedItem);

            Debug.Log($"{name} dropped {selectedItem.itemName}.");
        }
    }
}
