#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DungeonGame.Editor
{
    [CustomEditor(typeof(DungeonPlayer))]
    public class DungeonPlayerEditor : UnityEditor.Editor
    {
        private DungeonPlayer player;
        private WeaponDefinition weaponToAdd;
        private DungeonPlayer reviveTarget;

        private void OnEnable() => player = (DungeonPlayer)target;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("LIVE PLAYER DEBUG", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying == false))
            {
                DrawLiveStats();
                DrawStatButtons();
                // DrawEquipmentControls();
                DrawCombatButtons();
                //DrawInventoryControls();
            }

            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Enter Play Mode to use the debug buttons. Assign the class, abilities, and weapon assets above first.", MessageType.Info);

            if (GUI.changed && !Application.isPlaying)
                EditorUtility.SetDirty(player);
        }

        private void DrawLiveStats()
        {
            EditorGUILayout.LabelField("Derived Stats", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Level", player.Level.ToString());
            EditorGUILayout.LabelField("HP", $"{player.CurrentHP} / {player.MaxHP}");
            EditorGUILayout.LabelField("MP", $"{player.CurrentMP} / {player.MaxMP}");
            EditorGUILayout.LabelField("Strength / Physical Attack", player.Strength.ToString());
            EditorGUILayout.LabelField("Dexterity / Dodge", $"{player.Dexterity} / {player.DodgeChance:P1}");
            EditorGUILayout.LabelField("Intelligence / Magical Attack", player.Intelligence.ToString());
            EditorGUILayout.LabelField("Physical Defense", player.PhysicalDefense.ToString());
            EditorGUILayout.LabelField("Magical Defense", player.MagicalDefense.ToString());
            EditorGUILayout.LabelField("Constitution", player.Constitution.ToString());
            EditorGUILayout.LabelField("Wisdom", player.Wisdom.ToString());
            EditorGUILayout.LabelField("Unspent Stat Points", player.AvailableStatPoints.ToString());
            EditorGUILayout.LabelField("Equipped Weapon", player.EquippedWeapon ? player.EquippedWeapon.displayName : "None");
        }

        private void DrawStatButtons()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Spend Stat Point", EditorStyles.boldLabel);
            DrawStatButton(StatType.Strength);
            DrawStatButton(StatType.Dexterity);
            DrawStatButton(StatType.Intelligence);
            DrawStatButton(StatType.Constitution);
            DrawStatButton(StatType.Wisdom);
        }

        private void DrawStatButton(StatType stat)
        {
            if (GUILayout.Button($"+1 {stat}"))
            {
                Undo.RecordObject(player, "Spend Player Stat Point");
                player.SpendStatPoint(stat);
                EditorUtility.SetDirty(player);
            }
        }

        //private void DrawEquipmentControls()
        //{
        //    EditorGUILayout.Space(6);
        //    EditorGUILayout.LabelField("Equipment Swap / Drop", EditorStyles.boldLabel);
        //    weaponToAdd = (WeaponDefinition)EditorGUILayout.ObjectField("Weapon", weaponToAdd, typeof(WeaponDefinition), false);
        //    using (new EditorGUILayout.HorizontalScope())
        //    {
        //        if (GUILayout.Button("Add Weapon to Inventory") && weaponToAdd != null)
        //        {
        //            Undo.RecordObject(player, "Add Weapon");
        //            player.AddWeaponToInventory(weaponToAdd);
        //        }
        //        if (GUILayout.Button("Equip Selected") && weaponToAdd != null)
        //        {
        //            Undo.RecordObject(player, "Equip Weapon");
        //            player.EquipWeapon(weaponToAdd);
        //        }
        //    }
        //    if (GUILayout.Button("Unequip Current Weapon"))
        //    {
        //        Undo.RecordObject(player, "Unequip Weapon");
        //        player.UnequipWeapon();
        //    }

        //    EditorGUILayout.LabelField("Inventory Weapons", EditorStyles.miniBoldLabel);
        //    foreach (WeaponDefinition weapon in player.Inventory.weapons.ToArray())
        //    {
        //        if (weapon == null) continue;
        //        using (new EditorGUILayout.HorizontalScope())
        //        {
        //            EditorGUILayout.LabelField(weapon.displayName);
        //            if (GUILayout.Button("Equip", GUILayout.Width(65)))
        //            {
        //                Undo.RecordObject(player, "Equip Inventory Weapon");
        //                player.EquipWeapon(weapon);
        //            }
        //            if (GUILayout.Button("Drop", GUILayout.Width(55)))
        //            {
        //                Undo.RecordObject(player, "Drop Weapon");
        //                player.Inventory.weapons.Remove(weapon);
        //            }
        //        }
        //    }
        //}

        private void DrawCombatButtons()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Combat Test Buttons", EditorStyles.boldLabel);
            if (GUILayout.Button("Basic Attack")) player.BasicAttack();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Use Main Ability 1")) player.UseMainAbility(0);
                if (GUILayout.Button("Use Main Ability 2")) player.UseMainAbility(1);
            }
            if (GUILayout.Button("Use Special Ability")) player.UseSpecialAbility();

            EditorGUILayout.LabelField("Cooldowns", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField("Main 1", $"{player.GetCooldownRemaining(0):0.00}s");
            EditorGUILayout.LabelField("Main 2", $"{player.GetCooldownRemaining(1):0.00}s");
            EditorGUILayout.LabelField("Special", $"{player.GetCooldownRemaining(2):0.00}s");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Take 10 Damage")) player.TryReceiveDamage(10);
                if (GUILayout.Button("Heal 10")) player.Heal(10);
                if (GUILayout.Button("Restore 10 MP")) player.RestoreMana(10);
            }
            if (GUILayout.Button("Gain Level (+2 Stat Points)")) player.GainExperienceLevel();
        }

        //private void DrawInventoryControls()
        //{
        //    EditorGUILayout.Space(6);
        //    EditorGUILayout.LabelField("Inventory Debug", EditorStyles.boldLabel);
        //    EditorGUILayout.LabelField("Health Potions", player.Inventory.healthPotions.ToString());
        //    EditorGUILayout.LabelField("Mana Potions", player.Inventory.manaPotions.ToString());
        //    EditorGUILayout.LabelField("Keys", player.Inventory.keys.ToString());
        //    EditorGUILayout.LabelField("Revive Crystals", player.Inventory.reviveCrystals.ToString());
        //    EditorGUILayout.LabelField("Red Crystals", player.Inventory.redCrystals.ToString());

        //    reviveTarget = (DungeonPlayer)EditorGUILayout.ObjectField("Fallen Teammate", reviveTarget, typeof(DungeonPlayer), true);
        //    if (GUILayout.Button("Revive Teammate With Crystal") && reviveTarget != null)
        //        player.ReviveWithCrystal(reviveTarget);
        //}
    }
}
#endif
