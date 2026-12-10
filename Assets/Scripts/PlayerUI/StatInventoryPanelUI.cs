using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonGame
{
    public class StatInventoryPanelUI : MonoBehaviour
    {
        [Header("Player References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerMovement playerMovement;

        [Header("Combat References")]
        [SerializeField] private Behaviour projectileShooter;
        [SerializeField] private PlayerAbilityInput abilityInput;
        [SerializeField] private WeaponAttack weaponAttack;
        [SerializeField] private WizardAbilityBehavior wizardAbilityBehavior;
        [SerializeField] private WarriorAbilityBehavior warriorAbilityBehavior;

        [Header("Player Information")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text playerClassText;
        [SerializeField] private TMP_Text playerLevelText;
        [SerializeField] private TMP_Text experienceText;

        [Header("Health and Mana")]
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text manaText;

        [Header("Stats")]
        [SerializeField] private TMP_Text strengthText;
        [SerializeField] private TMP_Text dexterityText;
        [SerializeField] private TMP_Text intelligenceText;
        [SerializeField] private TMP_Text constitutionText;
        [SerializeField] private TMP_Text wisdomText;
        [SerializeField] private TMP_Text availablePointsText;

        [Header("Stat Buttons")]
        [SerializeField] private Button strengthButton;
        [SerializeField] private Button dexterityButton;
        [SerializeField] private Button intelligenceButton;
        [SerializeField] private Button constitutionButton;
        [SerializeField] private Button wisdomButton;

        [Header("Equipped Weapon")]
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private TMP_Text weaponDescriptionText;
        [SerializeField] private TMP_Text weaponDamageText;

        [Header("Inventory")]
        [SerializeField] private TMP_Text healthPotionText;
        [SerializeField] private TMP_Text manaPotionText;
        [SerializeField] private TMP_Text keyText;
        [SerializeField] private TMP_Text reviveCrystalText;

        [Header("Panel Settings")]
        [SerializeField] private GameObject panel;
        [SerializeField] private bool disableCombatScriptsWhenOpen = true;

        private bool isOpen;

        private void Awake()
        {
            if (panel == null)
                panel = gameObject;

            BindButtons();

            if (player == null)
            {
                DungeonPlayer[] players =
                    FindObjectsByType<DungeonPlayer>(
                        FindObjectsSortMode.None);

                foreach (DungeonPlayer foundPlayer in players)
                {
                    if (foundPlayer.photonView == null ||
                        foundPlayer.photonView.IsMine)
                    {
                        player = foundPlayer;
                        break;
                    }
                }
            }

            if (player != null)
            {
                if (playerMovement == null)
                    playerMovement = player.GetComponent<PlayerMovement>();

                if (projectileShooter == null)
                    projectileShooter = player.GetComponent<ProjectileShooter>();

                if (abilityInput == null)
                    abilityInput = player.GetComponent<PlayerAbilityInput>();

                if (weaponAttack == null)
                    weaponAttack = player.GetComponent<WeaponAttack>();

                if (wizardAbilityBehavior == null)
                    wizardAbilityBehavior =
                        player.GetComponent<WizardAbilityBehavior>();

                if (warriorAbilityBehavior == null)
                    warriorAbilityBehavior =
                        player.GetComponent<WarriorAbilityBehavior>();
            }

            if (panel != null)
                panel.SetActive(false);
        }

        private void OnDestroy()
        {
            UnbindButtons();
        }

        private void Update()
        {
            if (isOpen)
                RefreshUI();
        }

        // --------------------------------------------------
        // PANEL
        // --------------------------------------------------

        public void TogglePanel()
        {
            if (isOpen)
                ClosePanel();
            else
                OpenPanel();
        }

        public void OpenPanel()
        {
            if (player == null)
                return;

            isOpen = true;

            if (panel != null)
                panel.SetActive(true);

            SetMovementLocked(true);

            // Unlock and show cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RefreshUI();
        }

        public void ClosePanel()
        {
            isOpen = false;

            if (panel != null)
                panel.SetActive(false);

            SetMovementLocked(false);

            // Lock and hide cursor
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void SetMovementLocked(bool locked)
        {
            if (!disableCombatScriptsWhenOpen)
                return;

            if (playerMovement != null)
                playerMovement.enabled = !locked;

            if (projectileShooter != null)
                projectileShooter.enabled = !locked;

            if (abilityInput != null)
                abilityInput.enabled = !locked;

            if (weaponAttack != null)
                weaponAttack.enabled = !locked;

            if (wizardAbilityBehavior != null)
                wizardAbilityBehavior.enabled = !locked;
            if (warriorAbilityBehavior != null)
                warriorAbilityBehavior.enabled = !locked;
        }

        // --------------------------------------------------
        // UI REFRESH
        // --------------------------------------------------

        public void RefreshUI()
        {
            if (player == null)
                return;

            RefreshPlayerInformation();
            RefreshStatsPanel();
            RefreshWeaponPanel();
            RefreshInventoryPanel();
        }

        private void RefreshPlayerInformation()
        {
            if (playerNameText != null)
                playerNameText.text = player.name;

            if (playerClassText != null)
                playerClassText.text = player.Class.ToString();

            if (playerLevelText != null)
                playerLevelText.text = "Level: " + player.Level;

            if (experienceText != null)
            {
                experienceText.text =
                    "XP: " + player.CurrentExperience +
                    " / " + player.ExperienceToNextLevel;
            }

            if (healthText != null)
            {
                healthText.text =
                    "HP: " + player.CurrentHP +
                    " / " + player.MaxHP;
            }

            if (manaText != null)
            {
                manaText.text =
                    "MP: " + player.CurrentMP +
                    " / " + player.MaxMP;
            }
        }

        // --------------------------------------------------
        // STATS
        // --------------------------------------------------

        private void RefreshStatsPanel()
        {
            if (strengthText != null)
                strengthText.text = "Strength: " + player.Strength;

            if (dexterityText != null)
                dexterityText.text = "Dexterity: " + player.Dexterity;

            if (intelligenceText != null)
                intelligenceText.text = "Intelligence: " + player.Intelligence;

            if (constitutionText != null)
                constitutionText.text = "Constitution: " + player.Constitution;

            if (wisdomText != null)
                wisdomText.text = "Wisdom: " + player.Wisdom;

            if (availablePointsText != null)
            {
                availablePointsText.text =
                    "Available Points: " + player.AvailableStatPoints;
            }

            bool canSpendPoints = player.AvailableStatPoints > 0;

            if (strengthButton != null)
                strengthButton.interactable = canSpendPoints;

            if (dexterityButton != null)
                dexterityButton.interactable = canSpendPoints;

            if (intelligenceButton != null)
                intelligenceButton.interactable = canSpendPoints;

            if (constitutionButton != null)
                constitutionButton.interactable = canSpendPoints;

            if (wisdomButton != null)
                wisdomButton.interactable = canSpendPoints;
        }

        public void SpendStrength()
        {
            SpendStat(StatType.Strength);
        }

        public void SpendDexterity()
        {
            SpendStat(StatType.Dexterity);
        }

        public void SpendIntelligence()
        {
            SpendStat(StatType.Intelligence);
        }

        public void SpendConstitution()
        {
            SpendStat(StatType.Constitution);
        }

        public void SpendWisdom()
        {
            SpendStat(StatType.Wisdom);
        }

        private void SpendStat(StatType stat)
        {
            if (player == null)
                return;

            if (player.SpendStatPoint(stat))
                RefreshUI();
        }

        // --------------------------------------------------
        // EQUIPPED WEAPON
        // --------------------------------------------------

        private void RefreshWeaponPanel()
        {
            if (player == null)
                return;

            WeaponDefinition weapon = player.EquippedWeapon;

            if (weapon == null)
            {
                if (weaponNameText != null)
                    weaponNameText.text = "No Weapon Equipped";

                if (weaponDescriptionText != null)
                    weaponDescriptionText.text = "";

                if (weaponDamageText != null)
                    weaponDamageText.text = "";

                return;
            }

            if (weaponNameText != null)
                weaponNameText.text = weapon.displayName;

            if (weaponDescriptionText != null)
                weaponDescriptionText.text = weapon.description;

            if (weaponDamageText != null)
            {
                string damageInfo = "";

                // Replace 'damage' with the exact array name
                // declared in your WeaponDefinition if different.
                if (weapon.damage != null)
                {
                    foreach (DamageRange damage in weapon.damage)
                    {
                        damageInfo +=
                            damage.type + ": " +
                            damage.minimum + " - " +
                            damage.maximum + "\n";
                    }
                }

                weaponDamageText.text = damageInfo;
            }
        }

        // --------------------------------------------------
        // INVENTORY
        // --------------------------------------------------

        private void RefreshInventoryPanel()
        {
            if (player == null || player.Inventory == null)
                return;

            if (healthPotionText != null)
            {
                healthPotionText.text =
                    "Health Potions: " +
                    player.Inventory.HealthPotions;
            }

            if (manaPotionText != null)
            {
                manaPotionText.text =
                    "Mana Potions: " +
                    player.Inventory.ManaPotions;
            }

            if (keyText != null)
            {
                keyText.text =
                    "Keys: " + player.Inventory.Keys;
            }

            if (reviveCrystalText != null)
            {
                reviveCrystalText.text =
                    "Revive Crystals: " +
                    player.Inventory.ReviveCrystals;
            }
        }

        // --------------------------------------------------
        // BUTTON EVENTS
        // --------------------------------------------------

        private void BindButtons()
        {
            if (strengthButton != null)
                strengthButton.onClick.AddListener(SpendStrength);

            if (dexterityButton != null)
                dexterityButton.onClick.AddListener(SpendDexterity);

            if (intelligenceButton != null)
                intelligenceButton.onClick.AddListener(SpendIntelligence);

            if (constitutionButton != null)
                constitutionButton.onClick.AddListener(SpendConstitution);

            if (wisdomButton != null)
                wisdomButton.onClick.AddListener(SpendWisdom);
        }

        private void UnbindButtons()
        {
            if (strengthButton != null)
                strengthButton.onClick.RemoveListener(SpendStrength);

            if (dexterityButton != null)
                dexterityButton.onClick.RemoveListener(SpendDexterity);

            if (intelligenceButton != null)
                intelligenceButton.onClick.RemoveListener(SpendIntelligence);

            if (constitutionButton != null)
                constitutionButton.onClick.RemoveListener(SpendConstitution);

            if (wisdomButton != null)
                wisdomButton.onClick.RemoveListener(SpendWisdom);
        }

        // --------------------------------------------------
        // EXTERNAL REFRESH
        // --------------------------------------------------

        public void SetPlayer(DungeonPlayer newPlayer)
        {
            player = newPlayer;

            if (player == null)
                return;

            playerMovement = player.GetComponent<PlayerMovement>();
            projectileShooter = player.GetComponent<ProjectileShooter>();
            abilityInput = player.GetComponent<PlayerAbilityInput>();
            weaponAttack = player.GetComponent<WeaponAttack>();
            wizardAbilityBehavior =
                player.GetComponent<WizardAbilityBehavior>();
            warriorAbilityBehavior =
    player.GetComponent<WarriorAbilityBehavior>();

            RefreshUI();
        }
    }
}