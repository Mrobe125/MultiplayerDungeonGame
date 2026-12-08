
using UnityEngine;

namespace DungeonGame
{
    [CreateAssetMenu(fileName = "NewItem", menuName = "Dungeon Game/Items/Item")]
    public class ItemDefinition : ScriptableObject
    {
        [Header("Item Information")]
        public string itemName;
        [TextArea] public string description;
        public Sprite icon;

        [Header("Item Type")]
        public InventoryItemType itemType;

        [Header("Weapon")]
        public WeaponDefinition weapon;

        [Header("Consumable")]
        [Min(1)] public int amount = 1;
    }
}
