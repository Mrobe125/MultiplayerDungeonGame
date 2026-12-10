
using System.Collections;
using Photon.Pun;
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class Projectile : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 15f;
        [SerializeField] private float lifetime = 5f;

        private int damage;
        private DamageType damageType;
        private GameObject owner;

        private PhotonView projectilePhotonView;

        private bool initialized;
        private bool hasHit;

        private void Awake()
        {
            projectilePhotonView = GetComponent<PhotonView>();
        }

        // =====================================================
        // INITIALIZATION
        // =====================================================

        public void Initialize(
            int projectileDamage,
            DamageType type,
            GameObject projectileOwner)
        {
            damage = projectileDamage;
            damageType = type;
            owner = projectileOwner;

            initialized = true;

            StartCoroutine(LifetimeRoutine());
        }

        [PunRPC]
        public void RPC_Initialize(
            int projectileDamage,
            int type,
            int attackerViewID)
        {
            GameObject projectileOwner = null;

            PhotonView attackerView =
                PhotonView.Find(attackerViewID);

            if (attackerView != null)
                projectileOwner = attackerView.gameObject;

            Initialize(
                projectileDamage,
                (DamageType)type,
                projectileOwner
            );
        }

        // =====================================================
        // MOVEMENT
        // =====================================================

        private void Update()
        {
            if (!initialized || hasHit)
                return;

            // Only the owning player moves the projectile.
            // PhotonTransformView synchronizes its position
            // to the other players.
            if (PhotonNetwork.InRoom &&
                (projectilePhotonView == null ||
                 !projectilePhotonView.IsMine))
            {
                return;
            }

            transform.position +=
                transform.forward * speed * Time.deltaTime;
        }

        // =====================================================
        // LIFETIME
        // =====================================================

        private IEnumerator LifetimeRoutine()
        {
            yield return new WaitForSeconds(lifetime);

            if (PhotonNetwork.InRoom)
            {
                // Only the owner destroys the network projectile.
                if (projectilePhotonView != null &&
                    projectilePhotonView.IsMine)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }

        // =====================================================
        // COLLISION
        // =====================================================

        private void OnTriggerEnter(Collider other)
        {
            if (!initialized || hasHit)
                return;

            // Only one client processes projectile collisions.
            if (PhotonNetwork.InRoom &&
                (projectilePhotonView == null ||
                 !projectilePhotonView.IsMine))
            {
                return;
            }

            // Ignore the player who fired the projectile.
            if (owner != null &&
                other.transform.root.gameObject ==
                owner.transform.root.gameObject)
            {
                return;
            }

            hasHit = true;

            // Find the enemy health component.
            EnemyHealthTest enemy =
                other.GetComponentInParent<EnemyHealthTest>();

            if (enemy != null)
            {
                // Calculate the actual impact position.
                Vector3 hitPoint =
                    other.ClosestPoint(transform.position);

                // Estimate the outward-facing surface normal.
                Vector3 hitNormal =
                    (hitPoint - other.bounds.center).normalized;

                if (hitNormal.sqrMagnitude < 0.001f)
                    hitNormal = -transform.forward;

                // Send damage, attacker, and impact location.
                // EnemyHealthTest handles shared health and
                // shared damage particle feedback.
                enemy.TakeDamage(
                    damage,
                    owner,
                    hitPoint,
                    hitNormal
                );

                Debug.Log(
                    $"Projectile hit {other.name} for " +
                    $"{damage} {damageType} damage."
                );
            }

            DestroyProjectile();
        }

        // =====================================================
        // DESTRUCTION
        // =====================================================

        private void DestroyProjectile()
        {
            if (PhotonNetwork.InRoom)
            {
                if (projectilePhotonView != null &&
                    projectilePhotonView.IsMine)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
