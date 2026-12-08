using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class WizardRangedAttack : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private Transform launchPoint;
        [SerializeField] private Animator animator;

        [Header("Projectile Settings")]
        [SerializeField] private MagicProjectile fallbackProjectilePrefab;
        [SerializeField] private float projectileSpeed = 24f;
        [SerializeField] private float projectileLifeSeconds = 4f;
        [SerializeField] private float attackAnimationDuration = 0.35f;
        [SerializeField] private LayerMask enemyLayerMask = ~0;
        [SerializeField] private string isAttackingBoolName = "IsAttacking";

        [Header("Gizmos")]
        [SerializeField] private bool drawOnlyWhenSelected = false;
        [SerializeField] private float gizmoLineLength = 8f;
        [SerializeField] private Color launchColor = Color.cyan;

        private int _isAttackingHash;
        private Coroutine _attackRoutine;

        public bool IsAttacking { get; private set; }

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (launchPoint == null)
                launchPoint = player != null ? player.transform : transform;

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _isAttackingHash = Animator.StringToHash(isAttackingBoolName);
        }

        private void OnDisable()
        {
            SetAttacking(false);
        }

        public void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            if (player == null || launchPoint == null || IsAttacking) return;

            StartAttackAnimation();

            MagicProjectile prefab = ResolveProjectilePrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[{name}] No MagicProjectile prefab found on equipped weapon or fallbackProjectilePrefab.", this);
                return;
            }

            Vector3 spawnPos = launchPoint.position;
            Vector3 facingDir = GetPlayerFacingDirection();

            int damageDealt = CalculateWeaponAndStatDamage();
            DamageType primaryType = ResolvePrimaryDamageType();

            MagicProjectile projectile = Instantiate(prefab, spawnPos, Quaternion.LookRotation(facingDir));
            projectile.Initialize(
                damage: damageDealt,
                damageType: primaryType,
                direction: facingDir,
                speed: projectileSpeed,
                lifeSeconds: projectileLifeSeconds,
                enemyLayerMask: enemyLayerMask,
                ownerRoot: player.transform.root
            );
        }

        private int CalculateWeaponAndStatDamage()
        {
            // DungeonPlayer.BasicAttack() already rolls EquippedWeapon.damage ranges,
            // adds PhysicalAttack/MagicalAttack scaling, and applies BerserkDamageMultiplier.
            int baseDamage = player.BasicAttack();
            return Mathf.Max(1, baseDamage);
        }

        private Vector3 GetPlayerFacingDirection()
        {
            Transform facingTransform = player != null ? player.transform : transform;
            Vector3 forward = facingTransform.forward;
            if (forward.sqrMagnitude < 0.0001f)
                return Vector3.forward;

            return forward.normalized;
        }

        private MagicProjectile ResolveProjectilePrefab()
        {
            WeaponDefinition weapon = player.EquippedWeapon;
            if (weapon != null && weapon.weaponPrefab != null)
            {
                MagicProjectile weaponProjectile = weapon.weaponPrefab.GetComponent<MagicProjectile>()
                    ?? weapon.weaponPrefab.GetComponentInChildren<MagicProjectile>();

                if (weaponProjectile != null)
                    return weaponProjectile;
            }

            return fallbackProjectilePrefab;
        }

        private DamageType ResolvePrimaryDamageType()
        {
            WeaponDefinition weapon = player.EquippedWeapon;
            if (weapon != null && weapon.damage != null && weapon.damage.Length > 0)
                return weapon.damage[0].type;

            return DamageType.Arcane;
        }

        private void StartAttackAnimation()
        {
            if (_attackRoutine != null)
                StopCoroutine(_attackRoutine);

            _attackRoutine = StartCoroutine(AttackBoolRoutine());
        }

        private IEnumerator AttackBoolRoutine()
        {
            SetAttacking(true);
            yield return new WaitForSeconds(attackAnimationDuration);
            SetAttacking(false);
            _attackRoutine = null;
        }

        private void SetAttacking(bool value)
        {
            IsAttacking = value;
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.SetBool(_isAttackingHash, value);
            }
        }

        private void OnDrawGizmos()
        {
            if (!drawOnlyWhenSelected)
                DrawLaunchGizmo();
        }

        private void OnDrawGizmosSelected()
        {
            if (drawOnlyWhenSelected)
                DrawLaunchGizmo();
        }

        private void DrawLaunchGizmo()
        {
            if (launchPoint == null) return;

            Vector3 dir = GetPlayerFacingDirection();
            Vector3 start = launchPoint.position;
            Vector3 end = start + dir * gizmoLineLength;

            Gizmos.color = launchColor;
            Gizmos.DrawSphere(start, 0.06f);
            Gizmos.DrawLine(start, end);
        }
    }
}