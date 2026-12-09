
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonGame
{
    public class PlayerHudUI : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerInventory inventory;

        [Header("HP & MP (Top-Left)")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private Slider mpSlider;
        [SerializeField] private TMP_Text mpText;

        [Header("Consumables (Bottom-Left)")]
        [SerializeField] private Image healthPotionIcon;
        [SerializeField] private TMP_Text healthPotionCountText;

        [SerializeField] private Image manaPotionIcon;
        [SerializeField] private TMP_Text manaPotionCountText;

        [SerializeField] private Image reviveJewelIcon;
        [SerializeField] private TMP_Text reviveJewelCountText;

        [Header("Abilities (Z, X, C)")]
        [SerializeField] private Image abilityZIcon;
        [SerializeField] private Image abilityXIcon;
        [SerializeField] private Image abilityCIcon;

        [Header("Cooldown Alpha")]
        [SerializeField, Range(0f, 1f)]
        private float cooldownAlpha = 0.35f;

        [SerializeField, Range(0f, 1f)]
        private float readyAlpha = 1f;

        [Header("Weapon (Bottom-Right)")]
        [SerializeField] private Image weaponIcon;
        [SerializeField] private TMP_Text weaponDamageText;
        [SerializeField] private bool hideWeaponIconWhenNone = true;

        [Header("Refresh")]
        [SerializeField] private float refreshInterval = 0.05f;

        private float refreshTimer;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (player == null)
                player = FindFirstObjectByType<DungeonPlayer>();

            if (inventory == null && player != null)
                inventory = player.GetComponent<PlayerInventory>();
        }

        private void OnEnable()
        {
            if (player != null)
                player.CombatLog += HandleCombatLog;

            RefreshAll();
        }

        private void OnDisable()
        {
            if (player != null)
                player.CombatLog -= HandleCombatLog;
        }

        private void Update()
        {
            refreshTimer += Time.deltaTime;

            if (refreshTimer >= Mathf.Max(0.01f, refreshInterval))
            {
                refreshTimer = 0f;
                RefreshAll();
            }
        }

        public void RefreshAll()
        {
            if (player == null) return;

            RefreshVitals();
            RefreshConsumables();
            RefreshAbilities();
            RefreshWeapon();
        }

        private void RefreshVitals()
        {
            int hp = player.CurrentHP;
            int maxHp = Mathf.Max(1, player.MaxHP);

            int mp = player.CurrentMP;
            int maxMp = Mathf.Max(0, player.MaxMP);

            if (hpSlider != null)
            {
                hpSlider.minValue = 0;
                hpSlider.maxValue = maxHp;
                hpSlider.value = Mathf.Clamp(hp, 0, maxHp);
            }

            if (hpText != null)
                hpText.text = $"{hp}/{maxHp}";

            if (mpSlider != null)
            {
                mpSlider.minValue = 0;
                mpSlider.maxValue = Mathf.Max(1, maxMp);
                mpSlider.value = Mathf.Clamp(mp, 0, maxMp);
            }

            if (mpText != null)
                mpText.text = $"{mp}/{maxMp}";
        }

        private void RefreshConsumables()
        {
            if (inventory == null && player != null)
                inventory = player.GetComponent<PlayerInventory>();

            if (inventory == null) return;

            // Health Potions
            if (healthPotionCountText != null)
                healthPotionCountText.text =
                    inventory.HealthPotions.ToString();

            // Mana Potions
            if (manaPotionCountText != null)
                manaPotionCountText.text =
                    inventory.ManaPotions.ToString();

            // Revive Jewels / Crystals
            if (reviveJewelCountText != null)
                reviveJewelCountText.text =
                    inventory.ReviveCrystals.ToString();
        }

        private void RefreshAbilities()
        {
            AbilityDefinition main0 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 0
                    ? player.MainAbilities[0] : null;

            AbilityDefinition main1 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 1
                    ? player.MainAbilities[1] : null;

            AbilityDefinition special = player.SpecialAbility;

            UpdateAbilitySlotIcon(abilityZIcon, main0);
            UpdateAbilitySlotIcon(abilityXIcon, main1);
            UpdateAbilitySlotIcon(abilityCIcon, special);

            RefreshCooldownsOnly();
        }

        private void RefreshCooldownsOnly()
        {
            if (player == null) return;

            AbilityDefinition main0 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 0
                    ? player.MainAbilities[0] : null;

            AbilityDefinition main1 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 1
                    ? player.MainAbilities[1] : null;

            AbilityDefinition special = player.SpecialAbility;

            UpdateCooldownVisual(0, main0, abilityZIcon);
            UpdateCooldownVisual(1, main1, abilityXIcon);
            UpdateCooldownVisual(2, special, abilityCIcon);
        }

        private void UpdateAbilitySlotIcon(
            Image iconImage,
            AbilityDefinition ability)
        {
            if (iconImage == null) return;

            iconImage.enabled = ability != null;
        }

        private void UpdateCooldownVisual(
            int slot,
            AbilityDefinition ability,
            Image iconImage)
        {
            if (iconImage == null) return;

            float remaining = player.GetCooldownRemaining(slot);

            float total = ability != null
                ? Mathf.Max(0.01f, ability.cooldownSeconds)
                : 1f;

            bool onCooldown = remaining > 0.01f;

            Color color = iconImage.color;

            if (onCooldown)
            {
                float progress =
                    1f - Mathf.Clamp01(remaining / total);

                color.a = Mathf.Lerp(
                    cooldownAlpha,
                    readyAlpha,
                    progress
                );
            }
            else
            {
                color.a = readyAlpha;
            }

            iconImage.color = color;
        }

        private void RefreshWeapon()
        {
            WeaponDefinition weapon = player.EquippedWeapon;

            if (weaponIcon != null)
            {
                Sprite sprite = ExtractWeaponSprite(weapon);

                weaponIcon.sprite = sprite;

                weaponIcon.enabled =
                    sprite != null || !hideWeaponIconWhenNone;
            }

            if (weaponDamageText != null)
                weaponDamageText.text = FormatWeaponDamage(weapon);
        }

        private Sprite ExtractWeaponSprite(WeaponDefinition weapon)
        {
            if (weapon == null || weapon.weaponPrefab == null)
                return null;

            SpriteRenderer sr =
                weapon.weaponPrefab.GetComponentInChildren<SpriteRenderer>();

            if (sr != null && sr.sprite != null)
                return sr.sprite;

            Image uiImg =
                weapon.weaponPrefab.GetComponentInChildren<Image>();

            if (uiImg != null && uiImg.sprite != null)
                return uiImg.sprite;

            return null;
        }

        private string FormatWeaponDamage(WeaponDefinition weapon)
        {
            if (weapon == null)
                return $"DMG: {player.PhysicalAttack} Physical";

            if (weapon.damage == null || weapon.damage.Length == 0)
                return $"{weapon.displayName}\nDMG: None";

            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < weapon.damage.Length; i++)
            {
                DamageRange dmg = weapon.damage[i];

                int min = Mathf.Max(0, dmg.minimum);
                int max = Mathf.Max(min, dmg.maximum);

                if (i > 0)
                    sb.AppendLine();

                sb.Append($"{dmg.type}: {min}-{max}");
            }

            return sb.ToString();
        }

        private void HandleCombatLog(string message)
        {
            if (isActiveAndEnabled)
                RefreshAll();
        }
    }
}
