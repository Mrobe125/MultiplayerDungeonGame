
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

namespace DungeonGame
{
    public class PlayerHudUI : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerInventory inventory;

        private PhotonView playerPhotonView;
        private bool isLocalPlayer;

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

        // --------------------------------------------------
        // INITIALIZATION
        // --------------------------------------------------

        private void Awake()
        {
            // Find the player belonging to this Canvas.
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            // Fallback: Find the locally owned player only.
            if (player == null)
            {
                DungeonPlayer[] players =
                    FindObjectsByType<DungeonPlayer>(
                        FindObjectsSortMode.None);

                foreach (DungeonPlayer foundPlayer in players)
                {
                    PhotonView view =
                        foundPlayer.GetComponent<PhotonView>();

                    if (view != null && view.IsMine)
                    {
                        player = foundPlayer;
                        break;
                    }
                }
            }

            if (player == null)
            {
                Debug.LogWarning(
                    "[PlayerHudUI] No player assigned or found.",
                    this
                );

                SetPlayerCanvasVisible(false);
                enabled = false;
                return;
            }

            // Get the PhotonView belonging to this player.
            playerPhotonView = player.GetComponent<PhotonView>();

            if (playerPhotonView == null)
            {
                Debug.LogError(
                    "[PlayerHudUI] Player prefab is missing PhotonView.",
                    player
                );

                SetPlayerCanvasVisible(false);
                enabled = false;
                return;
            }

            // Determine whether this is the local player's prefab.
            isLocalPlayer = playerPhotonView.IsMine;

            // Only the owning client sees this player's Canvas.
            SetPlayerCanvasVisible(isLocalPlayer);

            if (!isLocalPlayer)
            {
                // Remote HUD does not need to run.
                enabled = false;
                return;
            }

            // Assign the local player's inventory.
            if (inventory == null)
                inventory = player.GetComponent<PlayerInventory>();

            Debug.Log(
                $"[PlayerHudUI] HUD initialized. Local Player: {isLocalPlayer}",
                this
            );
        }

        private void SetPlayerCanvasVisible(bool visible)
        {
            // Find all Canvases belonging to this player prefab.
            Canvas[] canvases =
                player != null
                    ? player.GetComponentsInChildren<Canvas>(true)
                    : GetComponentsInChildren<Canvas>(true);

            foreach (Canvas canvas in canvases)
            {
                canvas.enabled = visible;
            }

            // Only the local player should interact with their HUD.
            GraphicRaycaster[] raycasters =
                player != null
                    ? player.GetComponentsInChildren<GraphicRaycaster>(true)
                    : GetComponentsInChildren<GraphicRaycaster>(true);

            foreach (GraphicRaycaster raycaster in raycasters)
            {
                raycaster.enabled = visible;
            }
        }

        // --------------------------------------------------
        // ENABLE / DISABLE
        // --------------------------------------------------

        private void OnEnable()
        {
            if (!isLocalPlayer || player == null)
                return;

            player.CombatLog += HandleCombatLog;

            RefreshAll();
        }

        private void OnDisable()
        {
            if (player != null && isLocalPlayer)
                player.CombatLog -= HandleCombatLog;
        }

        private void Update()
        {
            if (!isLocalPlayer || player == null)
                return;

            refreshTimer += Time.deltaTime;

            if (refreshTimer >= Mathf.Max(0.01f, refreshInterval))
            {
                refreshTimer = 0f;
                RefreshAll();
            }
        }

        // --------------------------------------------------
        // REFRESH ALL
        // --------------------------------------------------

        public void RefreshAll()
        {
            if (!isLocalPlayer || player == null)
                return;

            RefreshVitals();
            RefreshConsumables();
            RefreshAbilities();
            RefreshWeapon();
        }

        // --------------------------------------------------
        // HEALTH & MANA
        // --------------------------------------------------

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

        // --------------------------------------------------
        // CONSUMABLES
        // --------------------------------------------------

        private void RefreshConsumables()
        {
            if (inventory == null && player != null)
                inventory = player.GetComponent<PlayerInventory>();

            if (inventory == null)
                return;

            if (healthPotionCountText != null)
                healthPotionCountText.text =
                    inventory.HealthPotions.ToString();

            if (manaPotionCountText != null)
                manaPotionCountText.text =
                    inventory.ManaPotions.ToString();

            if (reviveJewelCountText != null)
                reviveJewelCountText.text =
                    inventory.ReviveCrystals.ToString();
        }

        // --------------------------------------------------
        // ABILITIES
        // --------------------------------------------------

        private void RefreshAbilities()
        {
            AbilityDefinition main0 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 0
                    ? player.MainAbilities[0]
                    : null;

            AbilityDefinition main1 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 1
                    ? player.MainAbilities[1]
                    : null;

            AbilityDefinition special = player.SpecialAbility;

            UpdateAbilitySlotIcon(abilityZIcon, main0);
            UpdateAbilitySlotIcon(abilityXIcon, main1);
            UpdateAbilitySlotIcon(abilityCIcon, special);

            RefreshCooldownsOnly();
        }

        private void RefreshCooldownsOnly()
        {
            if (player == null || !isLocalPlayer)
                return;

            AbilityDefinition main0 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 0
                    ? player.MainAbilities[0]
                    : null;

            AbilityDefinition main1 =
                player.MainAbilities != null &&
                player.MainAbilities.Count > 1
                    ? player.MainAbilities[1]
                    : null;

            AbilityDefinition special = player.SpecialAbility;

            UpdateCooldownVisual(0, main0, abilityZIcon);
            UpdateCooldownVisual(1, main1, abilityXIcon);
            UpdateCooldownVisual(2, special, abilityCIcon);
        }

        private void UpdateAbilitySlotIcon(
            Image iconImage,
            AbilityDefinition ability)
        {
            if (iconImage == null)
                return;

            iconImage.enabled = ability != null;
        }

        private void UpdateCooldownVisual(
            int slot,
            AbilityDefinition ability,
            Image iconImage)
        {
            if (iconImage == null)
                return;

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

        // --------------------------------------------------
        // WEAPON
        // --------------------------------------------------

        private void RefreshWeapon()
        {
            if (player == null || !isLocalPlayer)
                return;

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

        // --------------------------------------------------
        // COMBAT LOG
        // --------------------------------------------------

        private void HandleCombatLog(string message)
        {
            if (isActiveAndEnabled && isLocalPlayer)
                RefreshAll();
        }

        // --------------------------------------------------
        // PLAYER ASSIGNMENT
        // --------------------------------------------------

        public void SetPlayer(DungeonPlayer newPlayer)
        {
            if (player != null && isLocalPlayer)
                player.CombatLog -= HandleCombatLog;

            player = newPlayer;

            if (player == null)
            {
                isLocalPlayer = false;
                SetPlayerCanvasVisible(false);
                return;
            }

            playerPhotonView = player.GetComponent<PhotonView>();

            isLocalPlayer =
                playerPhotonView != null && playerPhotonView.IsMine;

            SetPlayerCanvasVisible(isLocalPlayer);

            if (!isLocalPlayer)
            {
                enabled = false;
                return;
            }

            inventory = player.GetComponent<PlayerInventory>();

            enabled = true;

            if (isActiveAndEnabled)
                player.CombatLog += HandleCombatLog;

            RefreshAll();
        }
    }
}
