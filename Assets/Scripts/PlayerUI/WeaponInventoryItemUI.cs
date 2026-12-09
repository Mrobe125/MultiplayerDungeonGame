
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonGame
{
    public class WeaponInventoryItemUI : MonoBehaviour
    {
        [Header("Weapon Text")]
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private TMP_Text weaponDescriptionText;
        [SerializeField] private TMP_Text weaponDamageText;

        [Header("Buttons")]
        [SerializeField] private Button equipButton;
        [SerializeField] private Button unequipButton;

        private DungeonPlayer player;
        private WeaponDefinition weapon;

        public void Setup(DungeonPlayer owner, WeaponDefinition weaponDefinition)
        {
            player = owner;
            weapon = weaponDefinition;

            if (player == null || weapon == null)
            {
                Debug.LogError("Weapon UI: Missing player or weapon.");
                return;
            }

            RefreshUI();

            equipButton.onClick.RemoveAllListeners();
            unequipButton.onClick.RemoveAllListeners();

            equipButton.onClick.AddListener(EquipWeapon);
            unequipButton.onClick.AddListener(UnequipWeapon);
        }

        public void RefreshUI()
        {
            if (player == null || weapon == null)
                return;

            if (weaponNameText != null)
                weaponNameText.text = weapon.displayName;

            if (weaponDescriptionText != null)
                weaponDescriptionText.text = weapon.description;

            if (weaponDamageText != null)
                weaponDamageText.text = FormatWeaponDamage();

            bool isEquipped = player.EquippedWeapon == weapon;

            if (equipButton != null)
                equipButton.interactable = !isEquipped;

            if (unequipButton != null)
                unequipButton.interactable = isEquipped;
        }

        private void EquipWeapon()
        {
            if (player == null || weapon == null)
                return;

            if (player.EquipWeapon(weapon))
                RefreshUI();
        }

        private void UnequipWeapon()
        {
            if (player == null || weapon == null)
                return;

            if (player.EquippedWeapon == weapon)
                player.UnequipWeapon();

            RefreshUI();
        }

        private string FormatWeaponDamage()
        {
            if (weapon.damage == null || weapon.damage.Length == 0)
                return "Damage: None";

            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < weapon.damage.Length; i++)
            {
                DamageRange damage = weapon.damage[i];

                if (i > 0)
                    sb.AppendLine();

                sb.Append(
                    $"{damage.type}: {damage.minimum} - {damage.maximum}"
                );
            }

            return sb.ToString();
        }
    }
}
