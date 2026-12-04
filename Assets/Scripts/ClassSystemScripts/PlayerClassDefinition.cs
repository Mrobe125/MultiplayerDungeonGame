using UnityEngine;

namespace DungeonGame
{
    [CreateAssetMenu(menuName = "Dungeon Game/Player Class", fileName = "NewPlayerClass")]
    public class PlayerClassDefinition : ScriptableObject
    {
        public PlayerClass playerClass;
        [Header("Starting Stats")]
        [Min(0)] public int strength = 20;
        [Min(0)] public int dexterity = 20;
        [Min(0)] public int intelligence = 20;
        [Min(0)] public int constitution = 20;
        [Min(0)] public int wisdom = 20;

        [Header("Progression")]
        [Min(0)] public int statPointsPerLevel = 2;
        [Min(0)] public int hpPerConstitution = 5;
        [Min(0)] public int mpPerWisdom = 5;

        [Header("Combat")]
        [Min(0)] public int basePhysicalDefensePerStrength = 1;
        [Min(0)] public int baseMagicDefensePerIntelligence = 1;
        [Range(0f, 1f)] public float dodgePerDexterity = 0.005f;
        [Range(0f, 0.9f)] public float maximumDodgeChance = 0.50f;
    }
}
