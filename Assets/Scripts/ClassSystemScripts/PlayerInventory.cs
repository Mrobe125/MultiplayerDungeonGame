using System.Collections.Generic;
using UnityEngine;

namespace DungeonGame
{
    [System.Serializable]
    public class PlayerInventory
    {
        [Min(0)] public int healthPotions;
        [Min(0)] public int manaPotions;
        [Min(0)] public int keys;
        [Min(0)] public int reviveCrystals;
        [Min(0)] public int warriorSpellScrolls;
        [Min(0)] public int wizardThrowingKnives;
        [Min(0)] public int redCrystals;

        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();
    }
}
