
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

        // IDamageable implementation.
        public void TakeDamage(float amount)
        {
            TakeDamage(amount, null);
        }

        // Called by projectiles that know their attacker.
        public void TakeDamage(float amount, GameObject attacker)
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

                // Send damage request to the Master Client.
                enemyPhotonView.RPC(
                    nameof(RpcApplyDamage),
                    RpcTarget.MasterClient,
                    amount,
                    attackerView.ViewID
                );
            }
            else
            {
                ApplyDamageInternal(amount, attacker);
            }
        }

        [PunRPC]
        private void RpcApplyDamage(
            float amount,
            int attackerViewID,
            PhotonMessageInfo info)
        {
            // Only the Master Client controls enemy health.
            if (!PhotonNetwork.IsMasterClient || isDead || amount <= 0f)
                return;

            PhotonView attackerView = PhotonView.Find(attackerViewID);

            if (attackerView == null)
                return;

            // Verify that the request came from the owner of the
            // attacking player's PhotonView.
            if (attackerView.OwnerActorNr != info.Sender.ActorNumber)
                return;

            ApplyDamageInternal(amount, attackerView.gameObject);
        }

        private void ApplyDamageInternal(float amount, GameObject attacker)
        {
            if (isDead || amount <= 0f)
                return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            Debug.Log(
                $"[{name}] Took {amount} damage. " +
                $"Remaining HP: {currentHealth}/{maxHealth}",
                this
            );

            if (currentHealth <= 0f)
                Die(attacker);
        }

        private void Die(GameObject attacker)
        {
            if (isDead)
                return;

            isDead = true;

            Debug.Log($"[{name}] Defeated!", this);

            AwardKillExperience(attacker);

            // Only the Master Client creates the drop.
            // For multiplayer visibility, EnemyDeathDrop must use
            // PhotonNetwork.Instantiate for its spawned item.
            EnemyDeathDrop drop = GetComponent<EnemyDeathDrop>();

            if (drop != null)
                drop.DropItem();

            DestroyEnemy();
        }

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
                // The Master Client awards XP to the attacking player.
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
                    // Scene-placed enemy: destroy its scene instance
                    // on every client through an RPC.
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
