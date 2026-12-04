using UnityEngine;

namespace DungeonGame
{
    [CreateAssetMenu(menuName = "Dungeon Game/Weapon", fileName = "NewWeapon")]
    public class WeaponDefinition : ScriptableObject
    {
        public string displayName = "New Weapon";
        public PlayerClass requiredClass;
        [TextArea] public string description;
        [Header("Damage Components")]
        public DamageRange[] damage = new DamageRange[0];
        [Header("Stat Modifiers")]
        public StatModifier[] statModifiers = new StatModifier[0];
        [Header("Damage Resistance Modifiers")]
        public DamageResistance[] resistanceModifiers = new DamageResistance[0];
    }
}
