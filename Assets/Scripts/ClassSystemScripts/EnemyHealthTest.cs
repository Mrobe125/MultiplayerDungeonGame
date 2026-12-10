
using Photon.Pun;
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class EnemyHealthTest : MonoBehaviour, IDamageable
    {
        [Header("Enemy Health")]
        [SerializeField] private float maxHealth = 100f;

        [Header("Experience Reward")]
        [SerializeField, Min(0)] private int experienceReward = 50;

        [Header("Damage Feedback")]
        [SerializeField] private ParticleSystem damageParticlePrefab;
        [SerializeField] private float damageEffectLifetime = 3f;

        private float currentHealth;
        private bool isDead;

        private PhotonView enemyPhotonView;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => isDead;

        private void Awake()
        {
            enemyPhotonView = GetComponent<PhotonView>();
            currentHealth = maxHealth;
        }

        // =====================================================
        // DAMAGE ENTRY POINTS
        // =====================================================

        // IDamageable implementation.
        public void TakeDamage(float amount)
        {
            TakeDamage(
                amount,
                null,
                transform.position,
                Vector3.up
            );
        }

        // Used by projectiles or attacks that know the attacker.
        public void TakeDamage(float amount, GameObject attacker)
        {
            TakeDamage(
                amount,
                attacker,
                transform.position,
                Vector3.up
            );
        }

        // Used by melee attacks that know the exact hit location.
        public void TakeDamage(
            float amount,
            GameObject attacker,
            Vector3 hitPoint,
            Vector3 hitNormal)
        {
            if (isDead || amount <= 0f)
                return;

            if (PhotonNetwork.InRoom)
            {
                if (attacker == null)
                {
                    Debug.LogWarning(
                        "Network enemy damage request has no attacker.",
                        this
                    );
                    return;
                }

                PhotonView attackerView =
                    attacker.GetComponent<PhotonView>();

                if (attackerView == null)
                {
                    attackerView =
                        attacker.GetComponentInParent<PhotonView>();
                }

                if (attackerView == null || !attackerView.IsMine)
                    return;

                // Send the damage request to the Master Client.
                enemyPhotonView.RPC(
                    nameof(RpcApplyDamage),
                    RpcTarget.MasterClient,
                    amount,
                    attackerView.ViewID,
                    hitPoint,
                    hitNormal
                );
            }
            else
            {
                // Offline damage.
                ApplyDamageInternal(
                    amount,
                    attacker,
                    hitPoint,
                    hitNormal
                );
            }
        }

        // =====================================================
        // PHOTON DAMAGE PROCESSING
        // =====================================================

        [PunRPC]
        private void RpcApplyDamage(
            float amount,
            int attackerViewID,
            Vector3 hitPoint,
            Vector3 hitNormal,
            PhotonMessageInfo info)
        {
            // Only the Master Client controls enemy health.
            if (!PhotonNetwork.IsMasterClient || isDead || amount <= 0f)
                return;

            PhotonView attackerView =
                PhotonView.Find(attackerViewID);

            if (attackerView == null)
                return;

            // Verify that the damage request came from
            // the owner of the attacking player's PhotonView.
            if (attackerView.OwnerActorNr != info.Sender.ActorNumber)
                return;

            ApplyDamageInternal(
                amount,
                attackerView.gameObject,
                hitPoint,
                hitNormal
            );
        }

        // =====================================================
        // APPLY DAMAGE
        // =====================================================

        private void ApplyDamageInternal(
            float amount,
            GameObject attacker,
            Vector3 hitPoint,
            Vector3 hitNormal)
        {
            if (isDead || amount <= 0f)
                return;

            // Update health on the authoritative client.
            currentHealth = Mathf.Max(
                0f,
                currentHealth - amount
            );

            Debug.Log(
                $"[{name}] Took {amount} damage. " +
                $"Remaining HP: {currentHealth}/{maxHealth}",
                this
            );

            if (PhotonNetwork.InRoom)
            {
                // Synchronize enemy health to every player.
                enemyPhotonView.RPC(
                    nameof(RpcSyncHealth),
                    RpcTarget.All,
                    currentHealth,
                    currentHealth <= 0f
                );

                // Show the damage particle effect on every player.
                enemyPhotonView.RPC(
                    nameof(RpcPlayDamageEffect),
                    RpcTarget.All,
                    hitPoint,
                    hitNormal
                );
            }
            else
            {
                // Offline feedback.
                PlayDamageEffect(hitPoint, hitNormal);
            }

            if (currentHealth <= 0f)
                Die(attacker);
        }

        // =====================================================
        // SYNCHRONIZE HEALTH
        // =====================================================

        [PunRPC]
        private void RpcSyncHealth(
            float syncedHealth,
            bool dead)
        {
            currentHealth = Mathf.Clamp(
                syncedHealth,
                0f,
                maxHealth
            );

            isDead = dead;
        }

        // =====================================================
        // DAMAGE PARTICLE FEEDBACK
        // =====================================================

        [PunRPC]
        private void RpcPlayDamageEffect(
            Vector3 hitPoint,
            Vector3 hitNormal)
        {
            PlayDamageEffect(hitPoint, hitNormal);
        }

        private void PlayDamageEffect(
            Vector3 hitPoint,
            Vector3 hitNormal)
        {
            if (damageParticlePrefab == null)
                return;

            Vector3 direction =
                hitNormal.sqrMagnitude > 0.001f
                ? hitNormal.normalized
                : Vector3.up;

            Quaternion rotation =
                Quaternion.LookRotation(direction);

            // Instantiate locally on each client.
            // The RPC ensures every player sees the effect.
            ParticleSystem effect = Instantiate(
                damageParticlePrefab,
                hitPoint,
                rotation
            );

            effect.Play(true);

            ParticleSystem.MainModule main =
                effect.main;

            float particleLifetime =
                main.duration + main.startLifetime.constantMax;

            float destroyDelay = Mathf.Max(
                damageEffectLifetime,
                particleLifetime
            );

            Destroy(effect.gameObject, destroyDelay);
        }

        // =====================================================
        // DEATH
        // =====================================================

        private void Die(GameObject attacker)
        {
            if (isDead)
                return;

            isDead = true;

            Debug.Log($"[{name}] Defeated!", this);

            AwardKillExperience(attacker);

            // Only the Master Client creates the item drop.
            EnemyDeathDrop drop =
                GetComponent<EnemyDeathDrop>();

            if (drop != null)
                drop.DropItem();

            DestroyEnemy();
        }

        // =====================================================
        // EXPERIENCE
        // =====================================================

        private void AwardKillExperience(GameObject attacker)
        {
            if (attacker == null)
                return;

            PhotonView attackerView =
                attacker.GetComponent<PhotonView>();

            if (attackerView == null)
            {
                attackerView =
                    attacker.GetComponentInParent<PhotonView>();
            }

            if (attackerView == null)
                return;

            DungeonPlayer player =
                attackerView.GetComponent<DungeonPlayer>();

            if (player == null)
            {
                player =
                    attackerView.GetComponentInParent<DungeonPlayer>();
            }

            if (player == null)
                return;

            if (PhotonNetwork.InRoom)
            {
                // Award XP to the player who landed the killing blow.
                attackerView.RPC(
                    nameof(DungeonPlayer.RpcApplyExperience),
                    RpcTarget.All,
                    experienceReward
                );
            }
            else
            {
                player.AwardExperience(experienceReward);
            }

            Debug.Log(
                $"{player.name} earned {experienceReward} XP " +
                $"for defeating {name}."
            );
        }

        // =====================================================
        // NETWORK DESTRUCTION
        // =====================================================

        private void DestroyEnemy()
        {
            if (PhotonNetwork.InRoom)
            {
                // Network-instantiated enemy.
                if (enemyPhotonView.InstantiationId != 0)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
                else
                {
                    // Scene-placed enemy.
                    enemyPhotonView.RPC(
                        nameof(RpcDestroySceneEnemy),
                        RpcTarget.AllViaServer
                    );
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }

        [PunRPC]
        private void RpcDestroySceneEnemy()
        {
            Destroy(gameObject);
        }
    }
}
