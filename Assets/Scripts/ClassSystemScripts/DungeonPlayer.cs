using System;
using System.Collections.Generic;
using System.Linq;
using Photon.Pun;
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

        [Header("Death & Control Components (Optional Auto-Find)")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerAbilityInput abilityInput;
        [SerializeField] private WeaponAttack weaponAttack;
        [SerializeField] private WizardRangedAttack wizardRangedAttack;

        private Rigidbody _rb;
        private bool _wasDead;

        public event Action<string> CombatLog;
        public event Action<DungeonPlayer> PlayerDied;
        public event Action<DungeonPlayer> PlayerRevived;

        public bool IsDead => currentHP <= 0;
        public PlayerClass Class => classDefinition != null ? classDefinition.playerClass : PlayerClass.Warrior;
        public int Level => level;
        public int CurrentHP => currentHP;
        public int CurrentMP => currentMP;
        public int MaxHP => Mathf.Max(1, Constitution * (classDefinition ? classDefinition.hpPerConstitution : 5));
        public int MaxMP => Mathf.Max(0, Wisdom * (classDefinition ? classDefinition.mpPerWisdom : 5));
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
        public int PhysicalDefense => Strength * (classDefinition ? classDefinition.basePhysicalDefensePerStrength : 1);
        public int MagicalDefense => Intelligence * (classDefinition ? classDefinition.baseMagicDefensePerIntelligence : 1);
        public float DodgeChance => Mathf.Clamp01(Dexterity * (classDefinition ? classDefinition.dodgePerDexterity : 0.005f));
        public float BerserkDamageMultiplier => berserkTimeRemaining > 0 ? 1.5f : 1f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();

            if (classDefinition != null && strength == 0 && dexterity == 0 && intelligence == 0 &&
                constitution == 0 && wisdom == 0)
                ApplyClassDefaults();

            if (warriorAbilities == null) warriorAbilities = GetComponent<WarriorAbilityBehavior>();
            if (wizardAbilities == null) wizardAbilities = GetComponent<WizardAbilityBehavior>();
            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
            if (abilityInput == null) abilityInput = GetComponentInChildren<PlayerAbilityInput>();
            if (weaponAttack == null) weaponAttack = GetComponentInChildren<WeaponAttack>();
            if (wizardRangedAttack == null) wizardRangedAttack = GetComponentInChildren<WizardRangedAttack>();

            if (currentHP <= 0) currentHP = MaxHP;
            if (currentMP <= 0) currentMP = MaxMP;

            if (inventory == null)
                inventory = GetComponent<PlayerInventory>();

            EnsureCooldownArray();
            SyncDeathState(force: true);
        }

        private void Update()
        {
            SyncDeathState(force: false);
            if (IsDead) return;

            for (int i = 0; i < cooldownRemaining.Length; i++)
                cooldownRemaining[i] = Mathf.Max(0f, cooldownRemaining[i] - Time.deltaTime);

            berserkTimeRemaining = Mathf.Max(0f, berserkTimeRemaining - Time.deltaTime);
        }

        private void OnValidate()
        {
            EnsureCooldownArray();
            if (classDefinition == null) return;
            currentHP = Mathf.Clamp(currentHP, 0, MaxHP);
            currentMP = Mathf.Clamp(currentMP, 0, MaxMP);
        }

        private void EnsureCooldownArray()
        {
            if (cooldownRemaining == null || cooldownRemaining.Length != 3)
                Array.Resize(ref cooldownRemaining, 3);
        }

        [ContextMenu("Initialize From Class Defaults")]
        public void ApplyClassDefaults()
        {
            if (classDefinition == null) return;
            strength = classDefinition.strength;
            dexterity = classDefinition.dexterity;
            intelligence = classDefinition.intelligence;
            constitution = classDefinition.constitution;
            wisdom = classDefinition.wisdom;
            currentHP = MaxHP;
            currentMP = MaxMP;
            SyncDeathState(force: true);
        }

        public bool SpendStatPoint(StatType stat, int amount = 1)
        {
            if (IsDead || amount <= 0 || unspentStatPoints < amount) return false;
            switch (stat)
            {
                case StatType.Strength: strength += amount; break;
                case StatType.Dexterity: dexterity += amount; break;
                case StatType.Intelligence: intelligence += amount; break;
                case StatType.Constitution: constitution += amount; break;
                case StatType.Wisdom: wisdom += amount; break;
            }
            unspentStatPoints -= amount;
            return true;
        }

        public void GainExperienceLevel()
        {
            level++;
            unspentStatPoints += classDefinition != null ? classDefinition.statPointsPerLevel : 2;
            currentHP = MaxHP;
            currentMP = MaxMP;
            SyncDeathState(force: false);
            Log($"Level up! Level {level}. {unspentStatPoints} stat points available.");
        }

        public bool EquipWeapon(WeaponDefinition weapon)
        {
            if (IsDead || weapon == null || inventory == null)
                return false;

            if (weapon.requiredClass != Class)
            {
                Log($"Cannot equip {weapon.displayName}: class requirement is {weapon.requiredClass}.");
                return false;
            }

            if (!inventory.Weapons.Contains(weapon))
            {
                Log($"You do not own {weapon.displayName}.");
                return false;
            }

            if (equippedWeapon == weapon)
                return false;

            equippedWeapon = weapon;

            currentHP = Mathf.Min(currentHP, MaxHP);
            currentMP = Mathf.Min(currentMP, MaxMP);

            Log($"Equipped {weapon.displayName}.");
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

        public void AddWeaponToInventory(WeaponDefinition weapon)
        {
            if (inventory != null)
                inventory.AddWeapon(weapon);
        }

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
                total = Mathf.RoundToInt(PhysicalAttack * BerserkDamageMultiplier);
                Log($"Unarmed physical attack: {total}.");
                return total;
            }

            foreach (DamageRange component in equippedWeapon.damage)
            {
                int rolled = component.Roll();
                if (component.type == DamageType.Slashing ||
                    component.type == DamageType.Bludgeoning ||
                    component.type == DamageType.Piercing)
                    rolled += Mathf.RoundToInt(PhysicalAttack * 0.25f);
                else
                    rolled += Mathf.RoundToInt(MagicalAttack * 0.25f);

                total += Mathf.RoundToInt(rolled * BerserkDamageMultiplier);
            }
            Log($"Basic attack with {equippedWeapon.displayName}: {total} total damage (before target resistance).");
            return total;
        }

        public bool UseMainAbility(int slot)
        {
            if (IsDead) return false;
            if (slot < 0 || slot >= 2 || mainAbilities == null || slot >= mainAbilities.Length) return false;
            return UseAbility(mainAbilities[slot], slot);
        }

        public bool UseSpecialAbility()
        {
            if (IsDead) return false;
            return UseAbility(specialAbility, 2);
        }

        private bool UseAbility(AbilityDefinition ability, int slot)
        {
            if (IsDead) return false;
            if (ability == null) { Log("No ability assigned to this slot."); return false; }
            if (ability.requiredClass != Class) { Log("This ability belongs to another class."); return false; }
            EnsureCooldownArray();
            if (cooldownRemaining[slot] > 0f) { Log($"Ability cooling down: {cooldownRemaining[slot]:0.0}s."); return false; }
            if (currentMP < ability.manaCost) { Log("Not enough MP."); return false; }

            currentMP -= ability.manaCost;
            cooldownRemaining[slot] = ability.cooldownSeconds;

            if (ability.requiredClass == PlayerClass.Warrior && warriorAbilities != null)
                warriorAbilities.Execute(ability);
            else if (ability.requiredClass == PlayerClass.Wizard && wizardAbilities != null)
                wizardAbilities.Execute(ability);

            switch (ability.effect)
            {
                case AbilityEffect.Taunt:
                    isTaunting = true;
                    break;
                case AbilityEffect.Berserk:
                    berserkTimeRemaining = ability.durationSeconds > 0 ? ability.durationSeconds : 10f;
                    break;
                case AbilityEffect.MagicShield:
                    shieldValue += Mathf.Max(1f, MagicalAttack * ability.powerMultiplier);
                    break;
                case AbilityEffect.ArcaneBomb:
                    int bombDamage = Mathf.RoundToInt(BasicAttack() * ability.powerMultiplier);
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

        public bool TryReceiveDamage(int amount)
        {
            if (IsDead || amount <= 0) return false;
            if (UnityEngine.Random.value < DodgeChance)
            {
                Log("Dodged the incoming attack!");
                return false;
            }

            int absorbed = Mathf.Min(amount, Mathf.CeilToInt(shieldValue));
            shieldValue -= absorbed;
            int remaining = amount - absorbed;
            currentHP = Mathf.Max(0, currentHP - remaining);
            Log($"Received {remaining} damage. HP {currentHP}/{MaxHP}.");

            if (IsDead && PhotonNetwork.IsConnected && photonView != null)
            {
                photonView.RPC(nameof(RpcSetDeadState), RpcTarget.AllBuffered, true);
            }
            else
            {
                SyncDeathState(force: false);
            }

            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            currentHP = Mathf.Clamp(currentHP + amount, 0, MaxHP);
        }

        public void RestoreMana(int amount)
        {
            if (IsDead || amount <= 0) return;
            currentMP = Mathf.Clamp(currentMP + amount, 0, MaxMP);
        }

        public bool ReviveWithCrystal(DungeonPlayer fallenPlayer)
        {
            if (IsDead)
            {
                Log("Cannot revive another player while downed.");
                return false;
            }

            if (photonView != null && PhotonNetwork.InRoom && !photonView.IsMine)
                return false;

            if (fallenPlayer == null || fallenPlayer == this)
                return false;

            if (!fallenPlayer.IsDead)
            {
                Log("Target player is not downed.");
                return false;
            }

            if (inventory == null || !inventory.TryUseReviveCrystal())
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

                Debug.Log(
                    $"Sending revive RPC to {fallenPlayer.name}. " +
                    $"ViewID: {targetView.ViewID}, HP: {revivedHp}, MP: {revivedMp}"
                );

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

            Debug.Log(
                $"[{name}] Received Revive RPC! " +
                $"HP: {revivedHp}, MP: {revivedMp}"
            );

            ApplyReviveInternal(
                rescuerName,
                revivedHp,
                revivedMp
            );

            Debug.Log(
                $"[{name}] Revive RPC completed. " +
                $"Current HP: {currentHP}/{MaxHP}, " +
                $"Current MP: {currentMP}/{MaxMP}"
            );
        }

        private void ApplyReviveInternal(
            string rescuerName,
            int revivedHp,
            int revivedMp)
        {
            Debug.Log($"[{name}] Applying revive...");

            currentHP = Mathf.Clamp(revivedHp, 1, MaxHP);
            currentMP = Mathf.Clamp(revivedMp, 0, MaxMP);

            berserkTimeRemaining = 0f;
            isTaunting = false;
            shieldValue = 0f;

            SyncDeathState(force: true);

            Debug.Log(
                $"[{name}] Successfully revived by {rescuerName}. " +
                $"HP: {currentHP}/{MaxHP}, MP: {currentMP}/{MaxMP}"
            );

            Log($"Revived by {rescuerName}!");
        }

        private void SyncDeathState(bool force)
        {
            bool deadNow = IsDead;
            if (!force && deadNow == _wasDead) return;

            _wasDead = deadNow;

            bool canAct = !deadNow && (photonView == null || !PhotonNetwork.IsConnected || photonView.IsMine);
            SetControlsEnabled(canAct);

            if (deadNow)
            {
                if (_rb != null && !_rb.isKinematic)
                    _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);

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

            if (wizardRangedAttack != null)
                wizardRangedAttack.enabled = enabledState;

            if (warriorAbilities != null)
                warriorAbilities.enabled = enabledState;

            if (wizardAbilities != null)
                wizardAbilities.enabled = enabledState;
        }

        public float GetCooldownRemaining(int slot)
        {
            EnsureCooldownArray();
            return slot >= 0 && slot < cooldownRemaining.Length ? cooldownRemaining[slot] : 0f;
        }

        private int GetEquipmentBonus(StatType stat)
        {
            if (equippedWeapon == null || equippedWeapon.statModifiers == null) return 0;
            int total = 0;
            foreach (StatModifier modifier in equippedWeapon.statModifiers)
                if (modifier.stat == stat) total += modifier.amount;
            return total;
        }

        private void Log(string message)
        {
            Debug.Log($"[{name}] {message}", this);
            CombatLog?.Invoke(message);
        }
    }
}