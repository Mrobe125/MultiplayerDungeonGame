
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
        private bool deathProcessed;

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

        public void TakeDamage(float amount)
        {
            TakeDamage(amount, null, transform.position, Vector3.up);
        }

        public void TakeDamage(float amount, GameObject attacker)
        {
            TakeDamage(amount, attacker, transform.position, Vector3.up);
        }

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
                    attackerView = attacker.GetComponentInParent<PhotonView>();

                if (attackerView == null || !attackerView.IsMine)
                    return;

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
            if (!PhotonNetwork.IsMasterClient || isDead || amount <= 0f)
                return;

            PhotonView attackerView = PhotonView.Find(attackerViewID);

            if (attackerView == null)
                return;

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

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            Debug.Log(
                $"[{name}] Took {amount} damage. " +
                $"Remaining HP: {currentHealth}/{maxHealth}",
                this
            );

            if (PhotonNetwork.InRoom)
            {
                enemyPhotonView.RPC(
                    nameof(RpcSyncHealth),
                    RpcTarget.All,
                    currentHealth,
                    currentHealth <= 0f
                );

                enemyPhotonView.RPC(
                    nameof(RpcPlayDamageEffect),
                    RpcTarget.All,
                    hitPoint,
                    hitNormal
                );
            }
            else
            {
                PlayDamageEffect(hitPoint, hitNormal);
            }

            // Process death after synchronizing health.
            // deathProcessed prevents the synchronization RPC
            // from blocking the actual death logic.
            if (currentHealth <= 0f)
                Die(attacker);
        }

        // =====================================================
        // SYNCHRONIZE HEALTH
        // =====================================================

        [PunRPC]
        private void RpcSyncHealth(float syncedHealth, bool dead)
        {
            currentHealth = Mathf.Clamp(syncedHealth, 0f, maxHealth);

            // This can set isDead on the Master Client too.
            // It must NOT prevent Die() from processing death.
            if (dead)
                isDead = true;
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

            Quaternion rotation = Quaternion.LookRotation(direction);

            ParticleSystem effect = Instantiate(
                damageParticlePrefab,
                hitPoint,
                rotation
            );

            effect.Play(true);

            ParticleSystem.MainModule main = effect.main;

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
            // Separate from isDead because RpcSyncHealth can
            // already have set isDead on the Master Client.
            if (deathProcessed)
                return;

            deathProcessed = true;
            isDead = true;

            Debug.Log($"[{name}] Defeated!", this);

            AwardKillExperience(attacker);

            // Only the Master Client processes this death.
            EnemyDeathDrop drop = GetComponent<EnemyDeathDrop>();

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
                attackerView = attacker.GetComponentInParent<PhotonView>();

            if (attackerView == null)
                return;

            DungeonPlayer player =
                attackerView.GetComponent<DungeonPlayer>();

            if (player == null)
                player = attackerView.GetComponentInParent<DungeonPlayer>();

            if (player == null)
                return;

            if (PhotonNetwork.InRoom)
            {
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
                if (enemyPhotonView.InstantiationId != 0)
                {
                    PhotonNetwork.Destroy(gameObject);
                }
                else
                {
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
