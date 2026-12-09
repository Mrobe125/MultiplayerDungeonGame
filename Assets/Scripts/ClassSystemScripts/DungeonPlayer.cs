
using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class DungeonPlayer : MonoBehaviourPun
    {
        [Header("Class and Abilities")]
        [SerializeField] private PlayerClassDefinition classDefinition;
        [SerializeField] private AbilityDefinition[] mainAbilities = new AbilityDefinition[2];
        [SerializeField] private AbilityDefinition specialAbility;

        [Header("Progression")]
        [SerializeField, Min(1)] private int level = 1;
        [SerializeField, Min(0)] private int unspentStatPoints;
        [SerializeField] private int strength, dexterity, intelligence, constitution, wisdom;

        [Header("Experience")]
        [SerializeField, Min(0)] private int currentExperience;
        [SerializeField, Min(1)] private int experienceToNextLevel = 100;
        [SerializeField, Min(1f)] private float experienceGrowthMultiplier = 1.25f;

        [Header("Combat State")]
        [SerializeField] private int currentHP;
        [SerializeField] private int currentMP;
        [SerializeField] private WeaponDefinition equippedWeapon;
        [SerializeField] private PlayerInventory inventory;

        [Header("Runtime Effects")]
        [SerializeField] private bool isTaunting;
        [SerializeField] private float berserkTimeRemaining;
        [SerializeField] private float shieldValue;
        [SerializeField] private float[] cooldownRemaining = new float[3];

        [Header("Class Ability Behaviors")]
        [SerializeField] private WarriorAbilityBehavior warriorAbilities;
        [SerializeField] private WizardAbilityBehavior wizardAbilities;

        [Header("Death & Control Components")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerAbilityInput abilityInput;
        [SerializeField] private WeaponAttack weaponAttack;
        [SerializeField] private ProjectileShooter projectileShooter;

        private Rigidbody _rb;
        private bool _wasDead;

        public event Action<string> CombatLog;
        public event Action<DungeonPlayer> PlayerDied;
        public event Action<DungeonPlayer> PlayerRevived;

        public bool IsDead => currentHP <= 0;

        public PlayerClass Class =>
            classDefinition != null
                ? classDefinition.playerClass
                : PlayerClass.Warrior;

        public int Level => level;
        public int CurrentHP => currentHP;
        public int CurrentMP => currentMP;

        public int CurrentExperience => currentExperience;
        public int ExperienceToNextLevel => experienceToNextLevel;

        public float ExperienceProgress =>
            experienceToNextLevel > 0
                ? Mathf.Clamp01((float)currentExperience / experienceToNextLevel)
                : 0f;

        public int MaxHP =>
            Mathf.Max(1, Constitution *
            (classDefinition ? classDefinition.hpPerConstitution : 5));

        public int MaxMP =>
            Mathf.Max(0, Wisdom *
            (classDefinition ? classDefinition.mpPerWisdom : 5));

        public int Strength => strength + GetEquipmentBonus(StatType.Strength);
        public int Dexterity => dexterity + GetEquipmentBonus(StatType.Dexterity);
        public int Intelligence => intelligence + GetEquipmentBonus(StatType.Intelligence);
        public int Constitution => constitution + GetEquipmentBonus(StatType.Constitution);
        public int Wisdom => wisdom + GetEquipmentBonus(StatType.Wisdom);

        public WeaponDefinition EquippedWeapon => equippedWeapon;
        public PlayerInventory Inventory => inventory;
        public IReadOnlyList<AbilityDefinition> MainAbilities => mainAbilities;
        public AbilityDefinition SpecialAbility => specialAbility;
        public int AvailableStatPoints => unspentStatPoints;

        public int PhysicalAttack => Strength;
        public int MagicalAttack => Intelligence;

        public int PhysicalDefense =>
            Strength * (classDefinition ? classDefinition.basePhysicalDefensePerStrength : 1);

        public int MagicalDefense =>
            Intelligence * (classDefinition ? classDefinition.baseMagicDefensePerIntelligence : 1);

        public float DodgeChance =>
            Mathf.Clamp01(Dexterity *
            (classDefinition ? classDefinition.dodgePerDexterity : 0.005f));

        public float BerserkDamageMultiplier =>
            berserkTimeRemaining > 0 ? 1.5f : 1f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            if (classDefinition != null &&
                strength == 0 && dexterity == 0 &&
                intelligence == 0 && constitution == 0 && wisdom == 0)
            {
                ApplyClassDefaults();
            }

            if (warriorAbilities == null)
                warriorAbilities = GetComponent<WarriorAbilityBehavior>();

            if (wizardAbilities == null)
                wizardAbilities = GetComponent<WizardAbilityBehavior>();

            if (playerMovement == null)
                playerMovement = GetComponent<PlayerMovement>();

            if (abilityInput == null)
                abilityInput = GetComponentInChildren<PlayerAbilityInput>();

            if (weaponAttack == null)
                weaponAttack = GetComponentInChildren<WeaponAttack>();

            if (projectileShooter == null)
                projectileShooter = GetComponentInChildren<ProjectileShooter>();

            if (inventory == null)
                inventory = GetComponent<PlayerInventory>();

            if (currentHP <= 0)
                currentHP = MaxHP;

            if (currentMP <= 0)
                currentMP = MaxMP;

            EnsureCooldownArray();
            SyncDeathState(force: true);
        }

        private void Update()
        {
            SyncDeathState(force: false);

            if (IsDead)
                return;

            for (int i = 0; i < cooldownRemaining.Length; i++)
            {
                cooldownRemaining[i] = Mathf.Max(
                    0f,
                    cooldownRemaining[i] - Time.deltaTime
                );
            }

            berserkTimeRemaining = Mathf.Max(
                0f,
                berserkTimeRemaining - Time.deltaTime
            );
        }

        private void OnValidate()
        {
            EnsureCooldownArray();

            if (classDefinition == null)
                return;

            currentHP = Mathf.Clamp(currentHP, 0, MaxHP);
            currentMP = Mathf.Clamp(currentMP, 0, MaxMP);
            experienceToNextLevel = Mathf.Max(1, experienceToNextLevel);
        }

        private void EnsureCooldownArray()
        {
            if (cooldownRemaining == null || cooldownRemaining.Length != 3)
                Array.Resize(ref cooldownRemaining, 3);
        }

        [ContextMenu("Initialize From Class Defaults")]
        public void ApplyClassDefaults()
        {
            if (classDefinition == null)
                return;

            strength = classDefinition.strength;
            dexterity = classDefinition.dexterity;
            intelligence = classDefinition.intelligence;
            constitution = classDefinition.constitution;
            wisdom = classDefinition.wisdom;

            currentHP = MaxHP;
            currentMP = MaxMP;

            SyncDeathState(force: true);
        }

        // =====================================================
        // EXPERIENCE AND LEVELING
        // =====================================================

        public void AwardExperience(int amount)
        {
            if (amount <= 0)
                return;

            if (PhotonNetwork.InRoom)
            {
                // Only the owning player can initiate an XP award.
                if (!photonView.IsMine)
                    return;

                photonView.RPC(
                    nameof(RpcApplyExperience),
                    RpcTarget.All,
                    amount
                );
            }
            else
            {
                ApplyExperienceInternal(amount);
            }
        }

        // Called by the player's owner or the Master Client
        // after confirming an enemy kill.
        [PunRPC]
        public void RpcApplyExperience(int amount)
        {
            ApplyExperienceInternal(amount);
        }

        private void ApplyExperienceInternal(int amount)
        {
            if (amount <= 0)
                return;

            currentExperience += amount;

            Log(
                $"Received {amount} XP. " +
                $"Progress: {currentExperience}/{experienceToNextLevel} XP."
            );

            while (currentExperience >= experienceToNextLevel)
            {
                currentExperience -= experienceToNextLevel;

                experienceToNextLevel = Mathf.Max(
                    1,
                    Mathf.CeilToInt(
                        experienceToNextLevel * experienceGrowthMultiplier
                    )
                );

                GainExperienceLevel();
            }
        }

        public void GainExperienceLevel()
        {
            level++;

            unspentStatPoints +=
                classDefinition != null
                    ? classDefinition.statPointsPerLevel
                    : 2;

            currentHP = MaxHP;
            currentMP = MaxMP;

            SyncDeathState(force: false);

            Log(
                $"LEVEL UP! Level {level}. " +
                $"{unspentStatPoints} stat points available."
            );
        }

        // =====================================================
        // STAT POINTS
        // =====================================================

        public bool SpendStatPoint(StatType stat, int amount = 1)
        {
            if (IsDead || amount <= 0 || unspentStatPoints < amount)
                return false;

            switch (stat)
            {
                case StatType.Strength:
                    strength += amount;
                    break;

                case StatType.Dexterity:
                    dexterity += amount;
                    break;

                case StatType.Intelligence:
                    intelligence += amount;
                    break;

                case StatType.Constitution:
                    constitution += amount;
                    break;

                case StatType.Wisdom:
                    wisdom += amount;
                    break;

                default:
                    return false;
            }

            unspentStatPoints -= amount;
            return true;
        }

        // =====================================================
        // WEAPON EQUIPMENT
        // =====================================================

        public bool EquipWeapon(WeaponDefinition weapon)
        {
            if (IsDead || weapon == null)
                return false;

            if (weapon.requiredClass != Class)
            {
                Log(
                    $"Cannot equip {weapon.displayName}: " +
                    $"class requirement is {weapon.requiredClass}."
                );

                return false;
            }

            if (equippedWeapon == weapon)
            {
                Log($"{weapon.displayName} is already equipped.");
                return false;
            }

            WeaponDefinition previousWeapon = equippedWeapon;

            // Replace the currently equipped weapon.
            equippedWeapon = weapon;

            currentHP = Mathf.Min(currentHP, MaxHP);
            currentMP = Mathf.Min(currentMP, MaxMP);

            Log(
                previousWeapon != null
                    ? $"Swapped {previousWeapon.displayName} for {weapon.displayName}."
                    : $"Equipped {weapon.displayName}."
            );

            return true;
        }

        public void UnequipWeapon()
        {
            if (IsDead || equippedWeapon == null)
                return;

            Log($"Unequipped {equippedWeapon.displayName}.");

            equippedWeapon = null;

            currentHP = Mathf.Min(currentHP, MaxHP);
            currentMP = Mathf.Min(currentMP, MaxMP);
        }

        // =====================================================
        // BASIC ATTACK
        // =====================================================

        public int BasicAttack()
        {
            if (IsDead)
            {
                Log("Cannot attack while downed.");
                return 0;
            }

            int total = 0;

            if (equippedWeapon == null)
            {
                total = Mathf.RoundToInt(
                    PhysicalAttack * BerserkDamageMultiplier
                );

                Log($"Unarmed physical attack: {total}.");
                return total;
            }

            foreach (DamageRange component in equippedWeapon.damage)
            {
                int rolled = component.Roll();

                if (component.type == DamageType.Slashing ||
                    component.type == DamageType.Bludgeoning ||
                    component.type == DamageType.Piercing)
                {
                    rolled += Mathf.RoundToInt(PhysicalAttack * 0.25f);
                }
                else
                {
                    rolled += Mathf.RoundToInt(MagicalAttack * 0.25f);
                }

                total += Mathf.RoundToInt(
                    rolled * BerserkDamageMultiplier
                );
            }

            Log(
                $"Basic attack with {equippedWeapon.displayName}: " +
                $"{total} total damage (before target resistance)."
            );

            return total;
        }

        // =====================================================
        // ABILITIES
        // =====================================================

        public bool UseMainAbility(int slot)
        {
            if (IsDead)
                return false;

            if (slot < 0 || slot >= 2 ||
                mainAbilities == null ||
                slot >= mainAbilities.Length)
            {
                return false;
            }

            return UseAbility(mainAbilities[slot], slot);
        }

        public bool UseSpecialAbility()
        {
            if (IsDead)
                return false;

            return UseAbility(specialAbility, 2);
        }

        private bool UseAbility(AbilityDefinition ability, int slot)
        {
            if (IsDead)
                return false;

            if (ability == null)
            {
                Log("No ability assigned to this slot.");
                return false;
            }

            if (ability.requiredClass != Class)
            {
                Log("This ability belongs to another class.");
                return false;
            }

            EnsureCooldownArray();

            if (cooldownRemaining[slot] > 0f)
            {
                Log($"Ability cooling down: {cooldownRemaining[slot]:0.0}s.");
                return false;
            }

            if (currentMP < ability.manaCost)
            {
                Log("Not enough MP.");
                return false;
            }

            currentMP -= ability.manaCost;
            cooldownRemaining[slot] = ability.cooldownSeconds;

            if (ability.requiredClass == PlayerClass.Warrior &&
                warriorAbilities != null)
            {
                warriorAbilities.Execute(ability);
            }
            else if (ability.requiredClass == PlayerClass.Wizard &&
                     wizardAbilities != null)
            {
                wizardAbilities.Execute(ability);
            }

            switch (ability.effect)
            {
                case AbilityEffect.Taunt:
                    isTaunting = true;
                    break;

                case AbilityEffect.Berserk:
                    berserkTimeRemaining =
                        ability.durationSeconds > 0
                            ? ability.durationSeconds
                            : 10f;
                    break;

                case AbilityEffect.MagicShield:
                    shieldValue += Mathf.Max(
                        1f,
                        MagicalAttack * ability.powerMultiplier
                    );
                    break;

                case AbilityEffect.ArcaneBomb:
                    int bombDamage = Mathf.RoundToInt(
                        BasicAttack() * ability.powerMultiplier
                    );

                    Log($"Arcane Bomb detonated for {bombDamage} damage.");
                    break;

                case AbilityEffect.Charge:
                case AbilityEffect.Blink:
                    Log($"{ability.displayName} activated.");
                    break;
            }

            Log($"Used {ability.displayName}. MP {currentMP}/{MaxMP}.");

            return true;
        }

        // =====================================================
        // HEALTH AND DAMAGE
        // =====================================================

        public bool TryReceiveDamage(int amount)
        {
            if (IsDead || amount <= 0)
                return false;

            if (UnityEngine.Random.value < DodgeChance)
            {
                Log("Dodged the incoming attack!");
                return false;
            }

            int absorbed = Mathf.Min(
                amount,
                Mathf.CeilToInt(shieldValue)
            );

            shieldValue -= absorbed;

            int remaining = amount - absorbed;

            currentHP = Mathf.Max(0, currentHP - remaining);

            Log($"Received {remaining} damage. HP {currentHP}/{MaxHP}.");

            if (IsDead && PhotonNetwork.InRoom && photonView.IsMine)
            {
                photonView.RPC(
                    nameof(RpcSetDeadState),
                    RpcTarget.AllBuffered,
                    true
                );
            }
            else
            {
                SyncDeathState(force: false);
            }

            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0)
                return;

            currentHP = Mathf.Clamp(currentHP + amount, 0, MaxHP);
        }

        public void RestoreMana(int amount)
        {
            if (IsDead || amount <= 0)
                return;

            currentMP = Mathf.Clamp(currentMP + amount, 0, MaxMP);
        }

        // =====================================================
        // REVIVE
        // =====================================================

        public bool ReviveWithCrystal(DungeonPlayer fallenPlayer)
        {
            if (IsDead)
            {
                Log("Cannot revive another player while downed.");
                return false;
            }

            if (PhotonNetwork.InRoom && !photonView.IsMine)
                return false;

            if (fallenPlayer == null || fallenPlayer == this)
                return false;

            if (!fallenPlayer.IsDead)
            {
                Log("Target player is not downed.");
                return false;
            }

            if (inventory == null || inventory.ReviveCrystals <= 0)
            {
                Log("No Revive Crystals remaining.");
                return false;
            }

            int revivedHp = fallenPlayer.MaxHP;
            int revivedMp = fallenPlayer.MaxMP;

            if (PhotonNetwork.InRoom)
            {
                PhotonView targetView = fallenPlayer.photonView;

                if (targetView == null || targetView.ViewID == 0)
                {
                    Log("Revive failed: Target PhotonView is invalid.");
                    return false;
                }

                // Consume only after target validation.
                if (!inventory.TryUseReviveCrystal())
                    return false;

                targetView.RPC(
                    nameof(RpcApplyRevive),
                    RpcTarget.All,
                    photonView.ViewID,
                    revivedHp,
                    revivedMp
                );
            }
            else
            {
                if (!inventory.TryUseReviveCrystal())
                    return false;

                fallenPlayer.ApplyReviveInternal(
                    name,
                    revivedHp,
                    revivedMp
                );
            }

            Log($"Revive request sent for {fallenPlayer.name}.");

            return true;
        }

        [PunRPC]
        private void RpcSetDeadState(bool dead)
        {
            if (dead)
                currentHP = 0;

            SyncDeathState(force: true);
        }

        [PunRPC]
        private void RpcApplyRevive(
            int rescuerViewId,
            int revivedHp,
            int revivedMp)
        {
            string rescuerName = "a teammate";

            PhotonView rescuerView = PhotonView.Find(rescuerViewId);

            if (rescuerView != null)
                rescuerName = rescuerView.name;

            ApplyReviveInternal(
                rescuerName,
                revivedHp,
                revivedMp
            );
        }

        private void ApplyReviveInternal(
            string rescuerName,
            int revivedHp,
            int revivedMp)
        {
            currentHP = Mathf.Clamp(revivedHp, 1, MaxHP);
            currentMP = Mathf.Clamp(revivedMp, 0, MaxMP);

            berserkTimeRemaining = 0f;
            isTaunting = false;
            shieldValue = 0f;

            SyncDeathState(force: true);

            Log($"Revived by {rescuerName}!");
        }

        [PunRPC]
        public void RpcReceiveEnemyDamage(
    int amount,
    bool dodged,
    PhotonMessageInfo info)
        {
            // Only accept enemy damage requests from the Master Client.
            if (PhotonNetwork.InRoom && !info.Sender.IsMasterClient)
                return;

            if (IsDead || amount <= 0)
                return;

            if (dodged)
            {
                Log("Dodged the enemy's attack!");
                return;
            }

            currentHP = Mathf.Max(0, currentHP - amount);

            Log($"Received {amount} enemy damage. HP: {currentHP}/{MaxHP}.");

            if (IsDead)
            {
                SyncDeathState(force: true);
            }
        }

        // =====================================================
        // DEATH AND PLAYER CONTROLS
        // =====================================================

        private void SyncDeathState(bool force)
        {
            bool deadNow = IsDead;

            if (!force && deadNow == _wasDead)
                return;

            _wasDead = deadNow;

            bool canAct =
                !deadNow &&
                (!PhotonNetwork.InRoom || photonView.IsMine);

            SetControlsEnabled(canAct);

            if (deadNow)
            {
                if (_rb != null && !_rb.isKinematic)
                {
                    _rb.linearVelocity = new Vector3(
                        0f,
                        _rb.linearVelocity.y,
                        0f
                    );
                }

                Log("Player is downed! Movement and attacks disabled.");

                PlayerDied?.Invoke(this);
            }
            else
            {
                PlayerRevived?.Invoke(this);
            }
        }



        private void SetControlsEnabled(bool enabledState)
        {
            if (playerMovement != null)
                playerMovement.enabled = enabledState;

            if (abilityInput != null)
                abilityInput.enabled = enabledState;

            if (weaponAttack != null)
                weaponAttack.enabled = enabledState;

            if (projectileShooter != null)
                projectileShooter.enabled = enabledState;

            if (warriorAbilities != null)
                warriorAbilities.enabled = enabledState;

            if (wizardAbilities != null)
                wizardAbilities.enabled = enabledState;
        }

        // =====================================================
        // UTILITIES
        // =====================================================

        public float GetCooldownRemaining(int slot)
        {
            EnsureCooldownArray();

            return slot >= 0 && slot < cooldownRemaining.Length
                ? cooldownRemaining[slot]
                : 0f;
        }

        private int GetEquipmentBonus(StatType stat)
        {
            if (equippedWeapon == null ||
                equippedWeapon.statModifiers == null)
            {
                return 0;
            }

            int total = 0;

            foreach (StatModifier modifier in equippedWeapon.statModifiers)
            {
                if (modifier.stat == stat)
                    total += modifier.amount;
            }

            return total;
        }

        private void Log(string message)
        {
            Debug.Log($"[{name}] {message}", this);
            CombatLog?.Invoke(message);
        }
    }
}
