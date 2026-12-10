
using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyBase : MonoBehaviour
    {
        public enum State
        {
            Idle,
            Patrol,
            Pursuit,
            Attack
        }

        [Header("Current State")]
        public State currentState = State.Idle;

        [Header("Enemy Stats")]
        public float atk = 10f;
        public float speed = 3.5f;
        public float attackRange = 2f;
        public float attackCooldown = 1.5f;

        [Header("Detection & Movement")]
        public float detectionRange = 10f;
        public float loseTargetRange = 15f;

        [Header("NavMesh Settings")]
        [SerializeField] private float navMeshSearchRadius = 5f;
        [SerializeField] private float navMeshRetryInterval = 0.5f;
        [SerializeField] private float navMeshWaitTime = 10f;

        [Header("Patrol")]
        public Transform[] patrolPoints;

        [Header("Idle")]
        public float idleTime = 3f;

        private NavMeshAgent _agent;
        private Animator _anim;
        private PhotonView _photonView;

        private Transform _player;
        private DungeonPlayer _targetPlayer;

        private float _idleTimer;
        private float _attackTimer;

        private int _lastPatrolPoint = -1;
        private bool _patrolDestinationSet;
        private bool _agentReady;
        private bool _initializationStarted;

        private bool CanUseAgent =>
            _agent != null &&
            _agent.enabled &&
            _agent.isOnNavMesh;

        // =====================================================
        // INITIALIZATION
        // =====================================================

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _anim = GetComponentInChildren<Animator>();
            _photonView = GetComponent<PhotonView>();

            if (_agent != null)
                _agent.speed = speed;
        }

        private void Start()
        {
            // Only the Master Client controls enemy AI.
            if (PhotonNetwork.InRoom &&
                !PhotonNetwork.IsMasterClient)
            {
                if (_agent != null)
                    _agent.enabled = false;

                return;
            }

            StartCoroutine(InitializeEnemy());
        }

        private IEnumerator InitializeEnemy()
        {
            if (_initializationStarted)
                yield break;

            _initializationStarted = true;

            float elapsed = 0f;

            // Wait for the NavMesh to become available.
            while (elapsed < navMeshWaitTime)
            {
                if (TryPlaceOnNavMesh())
                {
                    _agentReady = true;

                    Debug.Log(
                        $"[{name}] Successfully placed on NavMesh.",
                        this
                    );

                    StartIdle();
                    yield break;
                }

                elapsed += navMeshRetryInterval;

                yield return new WaitForSeconds(
                    navMeshRetryInterval
                );
            }

            Debug.LogError(
                $"[{name}] Could not find a NavMesh within " +
                $"{navMeshWaitTime} seconds. Check the enemy spawn " +
                "position and make sure the dungeon NavMesh is generated.",
                this
            );
        }

        private bool TryPlaceOnNavMesh()
        {
            if (_agent == null)
                return false;

            // Search for the nearest NavMesh position.
            if (!NavMesh.SamplePosition(
                transform.position,
                out NavMeshHit hit,
                navMeshSearchRadius,
                NavMesh.AllAreas))
            {
                return false;
            }

            // Disable before moving the agent to a valid position.
            _agent.enabled = false;

            transform.position = hit.position;

            _agent.enabled = true;

            if (!_agent.isOnNavMesh)
            {
                Debug.LogWarning(
                    $"[{name}] Agent could not attach to NavMesh.",
                    this
                );

                _agent.enabled = false;

                return false;
            }

            _agent.speed = speed;

            return true;
        }

        // =====================================================
        // UPDATE
        // =====================================================

        private void Update()
        {
            // Only the Master Client controls enemy AI.
            if (PhotonNetwork.InRoom &&
                !PhotonNetwork.IsMasterClient)
                return;

            if (!_agentReady || !CanUseAgent)
                return;

            if (_targetPlayer == null)
                FindPlayer();

            switch (currentState)
            {
                case State.Idle:
                    UpdateIdle();
                    break;

                case State.Patrol:
                    UpdatePatrol();
                    break;

                case State.Pursuit:
                    UpdatePursuit();
                    break;

                case State.Attack:
                    UpdateAttack();
                    break;
            }
        }

        // =====================================================
        // IDLE
        // =====================================================

        private void UpdateIdle()
        {
            _idleTimer -= Time.deltaTime;

            if (_idleTimer <= 0f)
                StartPatrol();
        }

        private void StartIdle()
        {
            currentState = State.Idle;

            _idleTimer = idleTime;
            _patrolDestinationSet = false;

            if (CanUseAgent)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }

            ResetMovementAnimation();
        }

        // =====================================================
        // PATROL
        // =====================================================

        private void UpdatePatrol()
        {
            if (!CanUseAgent)
                return;

            UpdateMovementAnimation();

            if (!_patrolDestinationSet)
                return;

            if (!_agent.pathPending &&
                _agent.remainingDistance <=
                _agent.stoppingDistance + 0.1f)
            {
                StartIdle();
            }
        }

        private void StartPatrol()
        {
            if (!CanUseAgent)
                return;

            currentState = State.Patrol;

            _agent.isStopped = false;

            SetRandomPatrolPoint();
        }

        private void SetRandomPatrolPoint()
        {
            if (!CanUseAgent)
                return;

            if (patrolPoints == null ||
                patrolPoints.Length == 0)
            {
                StartIdle();
                return;
            }

            int randomIndex;

            do
            {
                randomIndex = Random.Range(
                    0,
                    patrolPoints.Length
                );
            }
            while (patrolPoints.Length > 1 &&
                   randomIndex == _lastPatrolPoint);

            _lastPatrolPoint = randomIndex;

            Transform point = patrolPoints[randomIndex];

            if (point == null)
            {
                StartIdle();
                return;
            }

            // Make sure the patrol point is on the NavMesh.
            if (!NavMesh.SamplePosition(
                point.position,
                out NavMeshHit hit,
                navMeshSearchRadius,
                NavMesh.AllAreas))
            {
                Debug.LogWarning(
                    $"[{name}] Patrol point {point.name} " +
                    "is not near the NavMesh.",
                    point
                );

                StartIdle();
                return;
            }

            _agent.isStopped = false;

            _patrolDestinationSet =
                _agent.SetDestination(hit.position);

            if (!_patrolDestinationSet)
                StartIdle();
        }

        // =====================================================
        // PLAYER DETECTION
        // =====================================================

        private void FindPlayer()
        {
            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                detectionRange
            );

            float closestDistance = float.MaxValue;

            foreach (Collider hit in hits)
            {
                DungeonPlayer player =
                    hit.GetComponentInParent<DungeonPlayer>();

                if (player == null || player.IsDead)
                    continue;

                float distance = Vector3.Distance(
                    transform.position,
                    player.transform.position
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;

                    _targetPlayer = player;
                    _player = player.transform;
                }
            }

            if (_targetPlayer != null)
                StartPursuit();
        }

        // =====================================================
        // PURSUIT
        // =====================================================

        private void StartPursuit()
        {
            if (!CanUseAgent)
                return;

            currentState = State.Pursuit;

            _patrolDestinationSet = false;

            _agent.isStopped = false;

            if (_player != null)
                _agent.SetDestination(_player.position);
        }

        private void UpdatePursuit()
        {
            if (!IsTargetValid())
            {
                ClearTarget();
                StartIdle();
                return;
            }

            float distance = Vector3.Distance(
                transform.position,
                _player.position
            );

            if (distance > loseTargetRange)
            {
                ClearTarget();
                StartIdle();
            }
            else if (distance <= attackRange)
            {
                StartAttack();
            }
            else
            {
                _agent.isStopped = false;

                _agent.SetDestination(_player.position);

                UpdateMovementAnimation();
            }
        }

        // =====================================================
        // ATTACK
        // =====================================================

        private void StartAttack()
        {
            if (!CanUseAgent)
                return;

            currentState = State.Attack;

            _patrolDestinationSet = false;

            _agent.isStopped = true;
            _agent.ResetPath();

            _attackTimer = 0f;

            ResetMovementAnimation();
        }

        private void UpdateAttack()
        {
            if (!IsTargetValid())
            {
                ClearTarget();
                StartIdle();
                return;
            }

            float distance = Vector3.Distance(
                transform.position,
                _player.position
            );

            if (distance > loseTargetRange)
            {
                ClearTarget();
                StartIdle();
                return;
            }

            if (distance > attackRange)
            {
                StartPursuit();
                return;
            }

            // Face the player while attacking.
            Vector3 direction =
                _player.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    10f * Time.deltaTime
                );
            }

            _attackTimer -= Time.deltaTime;

            if (_attackTimer <= 0f)
            {
                PerformAttack();

                _attackTimer = attackCooldown;
            }
        }

        private void PerformAttack()
        {
            if (!IsTargetValid())
                return;

            _anim?.Play("Attack");

            int damage = Mathf.Max(
                0,
                Mathf.RoundToInt(atk)
            );

            if (damage <= 0)
                return;

            if (PhotonNetwork.InRoom)
            {
                // Roll dodge once on the Master Client.
                bool dodged =
                    Random.value < _targetPlayer.DodgeChance;

                // Send the same result to every client.
                _targetPlayer.photonView.RPC(
                    nameof(DungeonPlayer.RpcReceiveEnemyDamage),
                    RpcTarget.All,
                    damage,
                    dodged
                );
            }
            else
            {
                _targetPlayer.TryReceiveDamage(damage);
            }

            Debug.Log(
                $"[{name}] Attacked {_targetPlayer.name} " +
                $"for {damage} damage."
            );
        }

        // =====================================================
        // TARGET VALIDATION
        // =====================================================

        private bool IsTargetValid()
        {
            return _targetPlayer != null &&
                   _player != null &&
                   !_targetPlayer.IsDead;
        }

        private void ClearTarget()
        {
            _player = null;
            _targetPlayer = null;
        }

        // =====================================================
        // ANIMATION
        // =====================================================

        private void UpdateMovementAnimation()
        {
            if (_anim == null ||
                speed <= 0f ||
                !CanUseAgent)
                return;

            Vector3 localVelocity =
                transform.InverseTransformDirection(
                    _agent.velocity
                );

            _anim.SetFloat(
                "Horizontal",
                localVelocity.x / speed
            );

            _anim.SetFloat(
                "Vertical",
                localVelocity.z / speed
            );
        }

        private void ResetMovementAnimation()
        {
            if (_anim == null)
                return;

            _anim.SetFloat("Horizontal", 0f);
            _anim.SetFloat("Vertical", 0f);
        }

        // =====================================================
        // GIZMOS
        // =====================================================

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position,
                detectionRange
            );

            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                transform.position,
                attackRange
            );

            Gizmos.color = Color.gray;

            Gizmos.DrawWireSphere(
                transform.position,
                loseTargetRange
            );

            Gizmos.color = Color.green;

            Gizmos.DrawWireSphere(
                transform.position,
                navMeshSearchRadius
            );
        }
    }
}
