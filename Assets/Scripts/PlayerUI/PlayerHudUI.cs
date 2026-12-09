using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonGame
{
    public class PlayerHudUI : MonoBehaviour
    {
        [Header("Player Reference")]
        [SerializeField] private DungeonPlayer player;

        [Header("HP & MP (Top-Left)")]
        [SerializeField] private Slider hpSlider;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private Slider mpSlider;
        [SerializeField] private TMP_Text mpText;

        [Header("Potions (Bottom-Left: 1 & 2)")]
        [SerializeField] private Image healthPotionIcon;
        [SerializeField] private TMP_Text healthPotionCountText;
        [SerializeField] private int healthPotionCount = 1;

        [SerializeField] private Image manaPotionIcon;
        [SerializeField] private TMP_Text manaPotionCountText;
        [SerializeField] private int manaPotionCount = 2;

        [Header("Abilities (Bottom-Left: Z, X, C)")]
        [SerializeField] private Image abilityZIcon;
        [SerializeField] private TMP_Text abilityZCooldownText;

        [SerializeField] private Image abilityXIcon;
        [SerializeField] private TMP_Text abilityXCooldownText;

        [SerializeField] private Image abilityCIcon;
        [SerializeField] private TMP_Text abilityCCooldownText;

        [Header("Cooldown Alpha")]
        [SerializeField, Range(0f, 1f)] private float cooldownAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float readyAlpha = 1f;

        [Header("Weapon (Bottom-Right)")]
        [SerializeField] private Image weaponIcon;
        [SerializeField] private TMP_Text weaponDamageText;
        [SerializeField] private bool hideWeaponIconWhenNone = true;

        [Header("Refresh")]
        [SerializeField] private float refreshInterval = 0.05f;

        private float _refreshTimer;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (player == null)
                player = FindFirstObjectByType<DungeonPlayer>();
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
            _refreshTimer += Time.deltaTime;
            if (_refreshTimer >= refreshInterval)
            {
                _refreshTimer = 0f;
                RefreshAll();
            }
            else
            {
                RefreshCooldownsOnly();
            }
        }

        public void SetHealthPotionCount(int count)
        {
            healthPotionCount = Mathf.Max(0, count);
            RefreshPotions();
        }

        public void SetManaPotionCount(int count)
        {
            manaPotionCount = Mathf.Max(0, count);
            RefreshPotions();
        }

        public void RefreshAll()
        {
            if (player == null) return;

            RefreshVitals();
            RefreshPotions();
            RefreshAbilities();
            RefreshWeapon();
        }

        private void RefreshVitals()
        {
            if (player == null) return;

            int hp = player.CurrentHP;
            int maxHp = Mathf.Max(1, player.MaxHP);
            int mp = player.CurrentMP;
            int maxMp = Mathf.Max(0, player.MaxMP);

            if (hpSlider != null)
            {
                hpSlider.minValue = 0f;
                hpSlider.maxValue = maxHp;
                hpSlider.value = Mathf.Clamp(hp, 0, maxHp);
            }

            if (hpText != null)
                hpText.text = $"{hp}/{maxHp}";

            if (mpSlider != null)
            {
                mpSlider.minValue = 0f;
                mpSlider.maxValue = maxMp;
                mpSlider.value = Mathf.Clamp(mp, 0, maxMp);
            }

            if (mpText != null)
                mpText.text = $"{mp}/{maxMp}";
        }

        private void RefreshPotions()
        {
            if (healthPotionCountText != null)
                healthPotionCountText.text = healthPotionCount.ToString();

            if (manaPotionCountText != null)
                manaPotionCountText.text = manaPotionCount.ToString();
        }

        private void RefreshAbilities()
        {
            AbilityDefinition main0 = (player.MainAbilities != null && player.MainAbilities.Count > 0)
                ? player.MainAbilities[0] : null;
            AbilityDefinition main1 = (player.MainAbilities != null && player.MainAbilities.Count > 1)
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

            AbilityDefinition main0 = (player.MainAbilities != null && player.MainAbilities.Count > 0)
                ? player.MainAbilities[0] : null;
            AbilityDefinition main1 = (player.MainAbilities != null && player.MainAbilities.Count > 1)
                ? player.MainAbilities[1] : null;
            AbilityDefinition special = player.SpecialAbility;

            UpdateCooldownVisual(0, main0, abilityZIcon, abilityZCooldownText);
            UpdateCooldownVisual(1, main1, abilityXIcon, abilityXCooldownText);
            UpdateCooldownVisual(2, special, abilityCIcon, abilityCCooldownText);
        }

        private void UpdateAbilitySlotIcon(Image iconImage, AbilityDefinition ability)
        {
            if (iconImage == null) return;
            iconImage.enabled = ability != null;
        }

        private void UpdateCooldownVisual(int slot, AbilityDefinition ability, Image iconImage, TMP_Text cdText)
        {
            float remaining = player.GetCooldownRemaining(slot);
            float total = ability != null ? Mathf.Max(0.01f, ability.cooldownSeconds) : 1f;
            bool onCooldown = remaining > 0.01f;

            if (iconImage != null)
            {
                Color c = iconImage.color;
                if (onCooldown)
                {
                    // Interpolates from cooldownAlpha toward readyAlpha as cooldown finishes
                    float progress = 1f - Mathf.Clamp01(remaining / total);
                    c.a = Mathf.Lerp(cooldownAlpha, readyAlpha, progress);
                }
                else
                {
                    c.a = readyAlpha;
                }
                iconImage.color = c;
            }

            if (cdText != null)
            {
                cdText.enabled = onCooldown;
                if (onCooldown)
                    cdText.text = remaining >= 1f ? $"{remaining:0}" : $"{remaining:0.0}";
            }
        }

        private void RefreshWeapon()
        {
            WeaponDefinition weapon = player.EquippedWeapon;

            if (weaponIcon != null)
            {
                Sprite sprite = ExtractWeaponSprite(weapon);
                weaponIcon.sprite = sprite;
                weaponIcon.enabled = sprite != null || !hideWeaponIconWhenNone;
            }

            if (weaponDamageText != null)
            {
                weaponDamageText.text = FormatWeaponDamage(weapon);
            }
        }

        private Sprite ExtractWeaponSprite(WeaponDefinition weapon)
        {
            if (weapon == null || weapon.weaponPrefab == null)
                return null;

            SpriteRenderer sr = weapon.weaponPrefab.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                return sr.sprite;

            Image uiImg = weapon.weaponPrefab.GetComponentInChildren<Image>();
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

        private void HandleCombatLog(string _)
        {
            if (isActiveAndEnabled)
                RefreshAll();
        }
    }
}