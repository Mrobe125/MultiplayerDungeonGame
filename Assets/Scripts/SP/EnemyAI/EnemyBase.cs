
using DungeonGame;
using UnityEngine;
using UnityEngine.AI;

public class EnemyBase : MonoBehaviour
{
    public enum State { Idle, Patrol, Pursuit, Attack }
    public State currentState = State.Idle;

    [Header("Enemy Stats")]
    /// <summary>
    /// The maximum health of the enemy.
    /// </summary>
    //public float maxHP = 100f;
    /// <summary>
    /// The current health of the enemy.
    /// </summary>
    //public float hp = 100f;
    /// <summary>
    /// The attack damage of the enemy.
    /// </summary>
    public float atk = 10f;
    /// <summary>
    /// The movement speed of the enemy.
    /// </summary>
    public float speed = 3.5f;
    /// <summary>
    /// The range within which the enemy can attack.
    /// </summary>
    public float attackRange = 2f;
    /// <summary>
    /// The cooldown period between attacks.
    /// </summary>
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
    private Transform _player;
    private IDamageable _target;

    private float _idleTimer;
    private float _attackTimer;

    private int _lastPatrolPoint = -1;
    private bool _patrolDestinationSet;

    public void Start()
    {
        _agent = GetComponent<NavMeshAgent>();
        _anim = GetComponentInChildren<Animator>();

        _agent.speed = speed;

        StartIdle();
    }

    public void Update()
    {
        if (_player == null)
            FindPlayer();

        switch (currentState)
        {
            case State.Idle:

                _idleTimer -= Time.deltaTime;

                if (_idleTimer <= 0)
                    StartPatrol();

                break;

            case State.Patrol:

                UpdateMovementAnimation();

                if (!_patrolDestinationSet)
                    break;

                if (!_agent.pathPending &&
                    (_agent.pathStatus == NavMeshPathStatus.PathComplete ||
                     _agent.remainingDistance <= _agent.stoppingDistance) &&
                    _agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
                {
                    StartIdle();
                }

                break;

            case State.Pursuit:

                if (_player == null)
                {
                    StartIdle();
                    break;
                }

                float distance = Vector3.Distance(
                    transform.position, _player.position);

                if (distance > loseTargetRange)
                {
                    _player = null;
                    _target = null;
                    StartIdle();
                }
                else if (distance <= attackRange)
                    StartAttack();
                else
                {
                    _agent.isStopped = false;
                    _agent.SetDestination(_player.position);

                    UpdateMovementAnimation();
                }

                break;

            case State.Attack:

                if (_player == null)
                {
                    StartIdle();
                    break;
                }

                float attackDistance = Vector3.Distance(
                    transform.position, _player.position);

                if (attackDistance > loseTargetRange)
                {
                    _player = null;
                    _target = null;
                    StartIdle();
                }
                else if (attackDistance > attackRange)
                    StartPursuit();
                else
                {
                    _attackTimer -= Time.deltaTime;

                    if (_attackTimer <= 0)
                    {
                        _anim?.Play("Attack");

                        _target?.TakeDamage(atk);

                        _attackTimer = attackCooldown;
                    }
                }

                break;
        }
    }

    private void UpdateMovementAnimation()
    {
        if (_anim == null || speed <= 0f)
            return;

        Vector3 localVelocity =
            transform.InverseTransformDirection(_agent.velocity);

        _anim.SetFloat("Horizontal", localVelocity.x / speed);
        _anim.SetFloat("Vertical", localVelocity.z / speed);
    }

    private void FindPlayer()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position, detectionRange);

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                _player = hit.transform;
                _target = hit.GetComponentInParent<IDamageable>();
                StartPursuit();
                return;
            }
        }
    }

    private void StartIdle()
    {
        currentState = State.Idle;
        _idleTimer = idleTime;

        _patrolDestinationSet = false;

        _agent.isStopped = true;
        _agent.ResetPath();

        ResetMovementAnimation();
    }

    private void StartPatrol()
    {
        currentState = State.Patrol;

        _agent.isStopped = false;

        SetRandomPatrolPoint();
    }

    private void StartPursuit()
    {
        currentState = State.Pursuit;

        _patrolDestinationSet = false;
        _agent.isStopped = false;

        if (_player != null)
            _agent.SetDestination(_player.position);
    }

    private void StartAttack()
    {
        currentState = State.Attack;

        _patrolDestinationSet = false;
        _agent.isStopped = true;
        _agent.ResetPath();

        _attackTimer = 0f;

        ResetMovementAnimation();
    }

    private void ResetMovementAnimation()
    {
        if (_anim == null)
            return;

        _anim.SetFloat("Horizontal", 0f);
        _anim.SetFloat("Vertical", 0f);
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

        bool destinationSet = _agent.SetDestination(point.position);

        _patrolDestinationSet = destinationSet;

        if (!destinationSet)
            StartIdle();
    }

    //public void TakeDamage(float damage)
    //{
    //    hp -= damage;

    //    if (hp <= 0) Destroy(gameObject);
        
    //}

    //public void TakeDamage(float amount)
    //{
    //    hp -= amount;
    //    Debug.Log($"[{name}] Hit! Took {amount} dmg. Remaining HP: {hp}/{maxHP}", this);

    //    if (hp <= 0)
    //    {
    //        Debug.Log($"[{name}] Defeated!", this);
    //        Die();


    //    }
    //}

    //private void Die()
    //{
    //    EnemyDeathDrop drop = GetComponent<EnemyDeathDrop>();

    //    if (drop != null)
    //        drop.DropItem();

    //    Destroy(gameObject);
    //}
}
