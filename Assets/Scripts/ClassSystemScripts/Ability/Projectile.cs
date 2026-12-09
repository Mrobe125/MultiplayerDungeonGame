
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

            PhotonView attackerView = PhotonView.Find(attackerViewID);

            if (attackerView != null)
                projectileOwner = attackerView.gameObject;

            Initialize(
                projectileDamage,
                (DamageType)type,
                projectileOwner
            );
        }

        private void Update()
        {
            if (!initialized || hasHit)
                return;

            transform.position +=
                transform.forward * speed * Time.deltaTime;
        }

        private IEnumerator LifetimeRoutine()
        {
            yield return new WaitForSeconds(lifetime);

            if (PhotonNetwork.InRoom)
            {
                // Only the projectile owner destroys it.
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

        private void OnTriggerEnter(Collider other)
        {
            if (!initialized || hasHit)
                return;

            // Only one client processes the projectile collision.
            if (PhotonNetwork.InRoom &&
                (projectilePhotonView == null ||
                 !projectilePhotonView.IsMine))
            {
                return;
            }

            // Ignore the player who fired the projectile.
            if (owner != null &&
                other.transform.root.gameObject == owner.transform.root.gameObject)
            {
                return;
            }

            hasHit = true;

            EnemyHealthTest enemy =
                other.GetComponentInParent<EnemyHealthTest>();

            if (enemy != null)
            {
                enemy.TakeDamage(damage, owner);

                Debug.Log(
                    $"Projectile hit {other.name} for " +
                    $"{damage} {damageType} damage."
                );
            }

            DestroyProjectile();
        }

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
