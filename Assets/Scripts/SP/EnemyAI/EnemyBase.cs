
using Photon.Pun;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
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

        private void Start()
        {
            _agent = GetComponent<NavMeshAgent>();
            _anim = GetComponentInChildren<Animator>();
            _photonView = GetComponent<PhotonView>();

            if (_agent != null)
                _agent.speed = speed;

            // Only the Master Client controls enemy AI.
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
            {
                if (_agent != null)
                    _agent.enabled = false;

                return;
            }

            StartIdle();
        }

        private void Update()
        {
            // Enemy AI is controlled by the Master Client.
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
                return;

            if (_agent == null || !_agent.enabled)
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

            if (_agent != null && _agent.enabled)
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
            UpdateMovementAnimation();

            if (!_patrolDestinationSet)
                return;

            if (!_agent.pathPending &&
                (_agent.pathStatus == NavMeshPathStatus.PathComplete ||
                 _agent.remainingDistance <= _agent.stoppingDistance) &&
                _agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
            {
                StartIdle();
            }
        }

        private void StartPatrol()
        {
            currentState = State.Patrol;

            _agent.isStopped = false;

            SetRandomPatrolPoint();
        }

        private void SetRandomPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                StartIdle();
                return;
            }

            int randomIndex;

            do
            {
                randomIndex = Random.Range(0, patrolPoints.Length);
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

            _agent.isStopped = false;

            bool destinationSet =
                _agent.SetDestination(point.position);

            _patrolDestinationSet = destinationSet;

            if (!destinationSet)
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
            Vector3 direction = _player.position - transform.position;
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

            int damage = Mathf.Max(0, Mathf.RoundToInt(atk));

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
                // Offline damage.
                _targetPlayer.TryReceiveDamage(damage);
            }

            Debug.Log(
                $"[{name}] Attacked {_targetPlayer.name} " +
                $"for {damage} damage."
            );
        }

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
            if (_anim == null || speed <= 0f || _agent == null)
                return;

            Vector3 localVelocity =
                transform.InverseTransformDirection(_agent.velocity);

            _anim.SetFloat("Horizontal", localVelocity.x / speed);
            _anim.SetFloat("Vertical", localVelocity.z / speed);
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
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);

            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, loseTargetRange);
        }
    }
}
