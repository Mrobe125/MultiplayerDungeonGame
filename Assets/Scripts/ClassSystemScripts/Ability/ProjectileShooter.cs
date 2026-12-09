
using Photon.Pun;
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
        private PhotonView playerPhotonView;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (player != null)
                playerPhotonView = player.photonView;
        }

        public void OnAttack(InputAction.CallbackContext context)
        {
            if (context.performed)
                Shoot();
        }

        public bool Shoot()
        {
            if (player == null ||
                projectilePrefab == null ||
                firingPoint == null)
            {
                Debug.LogWarning(
                    "ProjectileShooter is missing a required reference."
                );
                return false;
            }

            if (player.IsDead)
            {
                Debug.Log("Cannot shoot while downed.");
                return false;
            }

            // Only the owning player can shoot.
            if (PhotonNetwork.InRoom &&
                (playerPhotonView == null || !playerPhotonView.IsMine))
            {
                return false;
            }

            if (Time.time < nextFireTime)
                return false;

            WeaponDefinition weapon = player.EquippedWeapon;

            if (weapon == null)
            {
                Debug.Log("You need an equipped weapon to shoot.");
                return false;
            }

            if (weapon.damage == null || weapon.damage.Length == 0)
            {
                Debug.LogWarning(
                    "Equipped weapon has no damage information."
                );
                return false;
            }

            // Calculate projectile damage.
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

            GameObject projectileObject;

            if (PhotonNetwork.InRoom)
            {
                // Photon prefab must be inside a Resources folder.
                projectileObject = PhotonNetwork.Instantiate(
                    projectilePrefab.name,
                    firingPoint.position,
                    firingPoint.rotation
                );
            }
            else
            {
                // Local testing outside a Photon room.
                projectileObject = Instantiate(
                    projectilePrefab,
                    firingPoint.position,
                    firingPoint.rotation
                );
            }

            Projectile projectile =
                projectileObject.GetComponent<Projectile>();

            if (projectile == null)
            {
                Debug.LogError(
                    "Projectile prefab is missing Projectile.cs!"
                );

                DestroySpawnedProjectile(projectileObject);
                return false;
            }

            if (PhotonNetwork.InRoom)
            {
                PhotonView projectilePhotonView =
                    projectileObject.GetComponent<PhotonView>();

                if (projectilePhotonView == null)
                {
                    Debug.LogError(
                        "Projectile prefab is missing PhotonView!"
                    );

                    PhotonNetwork.Destroy(projectileObject);
                    return false;
                }

                // Initialize the projectile on every client.
                projectilePhotonView.RPC(
                    nameof(Projectile.RPC_Initialize),
                    RpcTarget.All,
                    totalDamage,
                    (int)damageType,
                    playerPhotonView.ViewID
                );
            }
            else
            {
                projectile.Initialize(
                    totalDamage,
                    damageType,
                    player.gameObject
                );
            }

            nextFireTime = Time.time + fireRate;

            Debug.Log(
                $"Fired {weapon.displayName}! " +
                $"Damage: {totalDamage} ({damageType})"
            );

            return true;
        }

        private void DestroySpawnedProjectile(GameObject projectileObject)
        {
            if (projectileObject == null)
                return;

            if (PhotonNetwork.InRoom)
                PhotonNetwork.Destroy(projectileObject);
            else
                Destroy(projectileObject);
        }
    }
}
