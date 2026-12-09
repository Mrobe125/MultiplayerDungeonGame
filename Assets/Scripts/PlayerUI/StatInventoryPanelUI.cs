using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonGame
{
    public class StatInventoryPanelUI : MonoBehaviour
    {
        [Header("Player & Movement References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private Behaviour projectileShooter;
        [SerializeField] private bool disableCombatScriptsWhenOpen = true;
        [SerializeField] private bool unlockCursorWhenOpen = true;

        [Header("Panels")]
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject statsPanel;
        [SerializeField] private GameObject weaponPanel;

        [Header("Player Info & Vitals Text")]
        [SerializeField] private TMP_Text classText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private TMP_Text mpText;
        [SerializeField] private TMP_Text unspentPointsText;

        [Header("Stat Value Text")]
        [SerializeField] private TMP_Text strengthText;
        [SerializeField] private TMP_Text dexterityText;
        [SerializeField] private TMP_Text constitutionText;
        [SerializeField] private TMP_Text intelligenceText;
        [SerializeField] private TMP_Text wisdomText;

        [Header("Stat Increase (+) Buttons")]
        [SerializeField] private Button addStrengthButton;
        [SerializeField] private Button addDexterityButton;
        [SerializeField] private Button addConstitutionButton;
        [SerializeField] private Button addIntelligenceButton;
        [SerializeField] private Button addWisdomButton;

        [Header("Weapon Info Text")]
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private TMP_Text weaponDescriptionText;
        [SerializeField] private TMP_Text weaponDamageText;

        [Header("Refresh")]
        [SerializeField] private float refreshInterval = 0.25f;

        private PlayerAbilityInput _abilityInput;
        private WeaponAttack _weaponAttack;
        private WizardRangedAttack _wizardRangedAttack;
        private WizardAbilityBehavior _wizardAbilityBehavior;

        [Header("Weapon Inventory List")]
        [SerializeField] private Transform weaponListContent;
        [SerializeField] private WeaponInventoryItemUI weaponEntryPrefab;

        private readonly List<WeaponInventoryItemUI> weaponEntries =
            new List<WeaponInventoryItemUI>();

        private readonly List<WeaponDefinition> displayedWeapons =
            new List<WeaponDefinition>();

        private float _refreshTimer;
        private bool _movementLockedByPanel;

        public bool IsOpen => rootPanel != null ? rootPanel.activeSelf : gameObject.activeSelf;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (player == null)
                player = FindFirstObjectByType<DungeonPlayer>();

            if (playerMovement == null && player != null)
                playerMovement = player.GetComponent<PlayerMovement>();

            if (playerMovement == null)
                playerMovement = FindFirstObjectByType<PlayerMovement>();

            if (player != null)
            {
                _abilityInput = player.GetComponentInChildren<PlayerAbilityInput>();
                _weaponAttack = player.GetComponentInChildren<WeaponAttack>();
                _wizardRangedAttack = player.GetComponentInChildren<WizardRangedAttack>();
                _wizardAbilityBehavior = player.GetComponentInChildren<WizardAbilityBehavior>();
            }

            BindButtons();
        }

        private void OnEnable()
        {
            BindButtons();
            if (player != null)
                player.CombatLog += HandleCombatLog;

            UpdateMovementLockState();
            RefreshUI();
        }

        private void OnDisable()
        {
            UnbindButtons();
            if (player != null)
                player.CombatLog -= HandleCombatLog;

            SetMovementLocked(false);
        }

        private void Update()
        {
            bool isOpen = IsOpen;
            if (isOpen != _movementLockedByPanel)
                UpdateMovementLockState();

            if (!isOpen) return;

            _refreshTimer += Time.deltaTime;
            if (_refreshTimer >= refreshInterval)
            {
                _refreshTimer = 0f;
                RefreshUI();
            }
        }

        public void TogglePanel()
        {
            if (rootPanel == null) return;
            bool nextState = !rootPanel.activeSelf;
            SetPanelOpen(nextState);
        }

        public void SetPanelOpen(bool open)
        {
            if (rootPanel != null)
                rootPanel.SetActive(open);

            UpdateMovementLockState();

            if (open)
                RefreshUI();
        }

        private void UpdateMovementLockState()
        {
            SetMovementLocked(IsOpen);
        }

        private void SetMovementLocked(bool locked)
        {
            _movementLockedByPanel = locked;

            if (playerMovement != null)
            {
                playerMovement.enabled = !locked;

                if (locked && playerMovement.TryGetComponent<Rigidbody>(out Rigidbody rb) && !rb.isKinematic)
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }
            }

            if (projectileShooter != null)
            {
                projectileShooter.enabled = !locked;
            }

            if (disableCombatScriptsWhenOpen)
            {
                if (_abilityInput != null) _abilityInput.enabled = !locked;
                if (_weaponAttack != null) _weaponAttack.enabled = !locked;
                if (_wizardRangedAttack != null) _wizardRangedAttack.enabled = !locked;
                if (_wizardAbilityBehavior != null) _wizardAbilityBehavior.enabled = !locked;
            }

            if (unlockCursorWhenOpen)
            {
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }
        }

        public void RefreshUI()
        {
            if (player == null) return;

            RefreshStatsPanel();
            RefreshWeaponPanel();
            RefreshWeaponInventory();
        }

        private void RefreshStatsPanel()
        {
            if (classText != null)
                classText.text = $"Class: {player.Class}";

            if (levelText != null)
                levelText.text = $"Level: {player.Level}";

            if (hpText != null)
                hpText.text = $"HP: {player.CurrentHP}/{player.MaxHP}";

            if (mpText != null)
                mpText.text = $"MP: {player.CurrentMP}/{player.MaxMP}";

            if (unspentPointsText != null)
                unspentPointsText.text = $"Unspent Stat Points: {player.AvailableStatPoints}";

            if (strengthText != null)
                strengthText.text = $"Strength: {player.Strength}";

            if (dexterityText != null)
                dexterityText.text = $"Dexterity: {player.Dexterity}";

            if (constitutionText != null)
                constitutionText.text = $"Constitution: {player.Constitution}";

            if (intelligenceText != null)
                intelligenceText.text = $"Intelligence: {player.Intelligence}";

            if (wisdomText != null)
                wisdomText.text = $"Wisdom: {player.Wisdom}";

            bool canSpend = player.AvailableStatPoints > 0;
            if (addStrengthButton != null) addStrengthButton.interactable = canSpend;
            if (addDexterityButton != null) addDexterityButton.interactable = canSpend;
            if (addConstitutionButton != null) addConstitutionButton.interactable = canSpend;
            if (addIntelligenceButton != null) addIntelligenceButton.interactable = canSpend;
            if (addWisdomButton != null) addWisdomButton.interactable = canSpend;
        }

        private void RefreshWeaponPanel()
        {
            WeaponDefinition weapon = player.EquippedWeapon;

            if (weapon == null)
            {
                if (weaponNameText != null)
                    weaponNameText.text = "Unarmed";

                if (weaponDescriptionText != null)
                    weaponDescriptionText.text = "No weapon equipped.";

                if (weaponDamageText != null)
                    weaponDamageText.text = $"Damage: {player.PhysicalAttack} (Physical)";

                return;
            }

            if (weaponNameText != null)
                weaponNameText.text = string.IsNullOrWhiteSpace(weapon.displayName)
                    ? "Unnamed Weapon"
                    : weapon.displayName;

            if (weaponDescriptionText != null)
                weaponDescriptionText.text = string.IsNullOrWhiteSpace(weapon.description)
                    ? "No description available."
                    : weapon.description;

            if (weaponDamageText != null)
                weaponDamageText.text = FormatWeaponDamage(weapon);
        }

        private string FormatWeaponDamage(WeaponDefinition weapon)
        {
            if (weapon == null || weapon.damage == null || weapon.damage.Length == 0)
                return "Damage: None";

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < weapon.damage.Length; i++)
            {
                DamageRange dmg = weapon.damage[i];
                int min = Mathf.Max(0, dmg.minimum);
                int max = Mathf.Max(min, dmg.maximum);

                if (i > 0)
                    sb.AppendLine();

                sb.Append($"{dmg.type}: {min} - {max}");
            }

            return sb.ToString();
        }

        private void RefreshWeaponInventory()
        {
            if (player == null || player.Inventory == null ||
                weaponListContent == null || weaponEntryPrefab == null)
                return;

            IReadOnlyList<WeaponDefinition> weapons = player.Inventory.Weapons;

            // Check whether the displayed weapon list has changed.
            bool rebuild = displayedWeapons.Count != weapons.Count;

            if (!rebuild)
            {
                for (int i = 0; i < weapons.Count; i++)
                {
                    if (displayedWeapons[i] != weapons[i])
                    {
                        rebuild = true;
                        break;
                    }
                }
            }

            // Rebuild the entries only when the inventory changes.
            if (rebuild)
            {
                foreach (WeaponInventoryItemUI entry in weaponEntries)
                {
                    if (entry != null)
                        Destroy(entry.gameObject);
                }

                weaponEntries.Clear();
                displayedWeapons.Clear();

                for (int i = 0; i < weapons.Count; i++)
                {
                    WeaponDefinition weapon = weapons[i];

                    if (weapon == null)
                        continue;

                    WeaponInventoryItemUI entry =
                        Instantiate(weaponEntryPrefab, weaponListContent);

                    entry.Setup(player, weapon);

                    weaponEntries.Add(entry);
                    displayedWeapons.Add(weapon);
                }
            }

            // Update button states and displayed information.
            foreach (WeaponInventoryItemUI entry in weaponEntries)
            {
                if (entry != null)
                    entry.RefreshUI();
            }
        }

        private void SpendStat(StatType stat)
        {
            if (player == null) return;
            if (player.SpendStatPoint(stat, 1))
            {
                RefreshUI();
            }
        }

        private void HandleCombatLog(string _)
        {
            if (isActiveAndEnabled)
                RefreshUI();
        }

        private void BindButtons()
        {
            UnbindButtons();
            if (addStrengthButton != null) addStrengthButton.onClick.AddListener(() => SpendStat(StatType.Strength));
            if (addDexterityButton != null) addDexterityButton.onClick.AddListener(() => SpendStat(StatType.Dexterity));
            if (addConstitutionButton != null) addConstitutionButton.onClick.AddListener(() => SpendStat(StatType.Constitution));
            if (addIntelligenceButton != null) addIntelligenceButton.onClick.AddListener(() => SpendStat(StatType.Intelligence));
            if (addWisdomButton != null) addWisdomButton.onClick.AddListener(() => SpendStat(StatType.Wisdom));
        }

        private void UnbindButtons()
        {
            if (addStrengthButton != null) addStrengthButton.onClick.RemoveAllListeners();
            if (addDexterityButton != null) addDexterityButton.onClick.RemoveAllListeners();
            if (addConstitutionButton != null) addConstitutionButton.onClick.RemoveAllListeners();
            if (addIntelligenceButton != null) addIntelligenceButton.onClick.RemoveAllListeners();
            if (addWisdomButton != null) addWisdomButton.onClick.RemoveAllListeners();
        }
    }
}