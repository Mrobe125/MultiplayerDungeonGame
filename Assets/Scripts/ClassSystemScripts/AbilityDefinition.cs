using UnityEngine;

namespace DungeonGame
{
    public enum AbilityEffect { Charge, Taunt, Blink, MagicShield, Berserk, ArcaneBomb }

    [CreateAssetMenu(menuName = "Dungeon Game/Ability", fileName = "NewAbility")]
    public class AbilityDefinition : ScriptableObject
    {
        public string displayName = "New Ability";
        public PlayerClass requiredClass;
        public AbilityEffect effect;
        [Min(0)] public int manaCost = 5;
        [Min(0f)] public float cooldownSeconds = 3.5f;
        [Min(0f)] public float durationSeconds = 0f;
        [Min(0f)] public float powerMultiplier = 1f;
        [TextArea] public string description;
    }
}
