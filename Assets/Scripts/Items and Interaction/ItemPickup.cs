
using UnityEngine;

namespace DungeonGame
{
    public class ItemPickup : MonoBehaviour
    {
        [Header("Item")]
        [SerializeField] private ItemDefinition item;

        public void Initialize(ItemDefinition newItem)
        {
            item = newItem;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerInventory inventory =
                other.GetComponentInParent<PlayerInventory>();

            if (inventory == null)
                return;

            if (inventory.TryAddItem(item))
            {
                Destroy(gameObject);
            }
        }
    }
}
