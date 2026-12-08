
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class ProjectileShooter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform firingPoint;

        [Header("Projectile Settings")]
        [SerializeField] private float fireRate = 0.5f;
        [SerializeField] private float intelligenceMultiplier = 0.5f;

        private float nextFireTime;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();
        }

        // Unity Player Input Event
        public void OnAttack(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                Shoot();
            }
        }

        public bool Shoot()
        {
            if (player == null || projectilePrefab == null || firingPoint == null)
                return false;

            if (Time.time < nextFireTime)
                return false;

            WeaponDefinition weapon = player.EquippedWeapon;

            if (weapon == null)
            {
                Debug.Log("You need an equipped weapon to shoot.");
                return false;
            }

            if (weapon.damage == null || weapon.damage.Length == 0)
                return false;

            int totalDamage = 0;

            foreach (DamageRange component in weapon.damage)
            {
                int rolledDamage = component.Roll();

                int intelligenceBonus = Mathf.RoundToInt(
                    player.Intelligence * intelligenceMultiplier
                );

                totalDamage += rolledDamage + intelligenceBonus;
            }

            totalDamage = Mathf.RoundToInt(
                totalDamage * player.BerserkDamageMultiplier
            );

            DamageType damageType = weapon.damage[0].type;

            GameObject projectileObject = Instantiate(
                projectilePrefab,
                firingPoint.position,
                firingPoint.rotation
            );

            Projectile projectile = projectileObject.GetComponent<Projectile>();

            if (projectile == null)
            {
                Destroy(projectileObject);
                Debug.LogError("Projectile prefab is missing Projectile.cs!");
                return false;
            }

            projectile.Initialize(
                totalDamage,
                damageType,
                player.gameObject
            );

            nextFireTime = Time.time + fireRate;

            Debug.Log(
                $"Fired {weapon.displayName}! Damage: {totalDamage} ({damageType})"
            );

            return true;
        }
    }
}
