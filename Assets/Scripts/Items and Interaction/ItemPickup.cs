
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(Collider))]
    public class ItemPickup : MonoBehaviour
    {
        [Header("Item Data")]
        [SerializeField] private ItemDefinition itemDefinition;

        public ItemDefinition Item => itemDefinition;

        private void OnTriggerEnter(Collider other)
        {
            PlayerInventory inventory =
                other.GetComponentInParent<PlayerInventory>();

            if (inventory == null || itemDefinition == null)
                return;

            if (inventory.TryAddItem(itemDefinition))
            {
                Destroy(gameObject);
            }
        }
    }
}
