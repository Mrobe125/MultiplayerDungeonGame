using System;
using UnityEngine;

namespace DungeonGame
{
    public enum PlayerClass { Warrior, Wizard }

    public enum DamageType
    {
        Arcane, Fire, Earth, Water, Air,
        Slashing, Bludgeoning, Piercing
    }

    public enum StatType
    {
        Strength, Dexterity, Intelligence, Constitution, Wisdom
    }

    [Serializable]
    public struct DamageRange
    {
        public DamageType type;
        [Min(0)] public int minimum;
        [Min(0)] public int maximum;

        public int Roll()
        {
            int min = Mathf.Max(0, minimum);
            int max = Mathf.Max(min, maximum);
            return UnityEngine.Random.Range(min, max + 1);
        }
    }

    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public int amount;
    }

    [Serializable]
    public struct DamageResistance
    {
        public DamageType type;
        [Range(0f, 1f)] public float percent;
    }
}
