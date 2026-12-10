
using DungeonGame;
using Photon.Pun;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DungeonPlayer player;
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private Animator animator;

    [Header("Attack Settings")]
    [SerializeField] private float fallbackRange = 2.5f;
    [SerializeField] private float attackAnimationDuration = 0.35f;
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private string isAttackingBoolName = "IsAttacking";

    [Header("Gizmos")]
    [SerializeField] private bool drawOnlyWhenSelected = false;
    [SerializeField] private Color rayColor = Color.yellow;
    [SerializeField] private Color hitColor = Color.red;

    private int _isAttackingHash;
    private Coroutine _attackRoutine;

    private bool _hasLastHit;
    private Vector3 _lastHitPoint;
    private Vector3 _lastHitNormal;

    public bool IsAttacking { get; private set; }

    private void Awake()
    {
        if (player == null)
            player = GetComponentInParent<DungeonPlayer>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        _isAttackingHash =
            Animator.StringToHash(isAttackingBoolName);
    }

    private void OnDisable()
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }

        SetAttacking(false);
    }

    public void OnAttackPerformed(
        InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        if (player == null || rayOrigin == null || IsAttacking)
            return;

        // Only allow the owning player to attack.
        PhotonView playerView =
            player.GetComponent<PhotonView>();

        if (PhotonNetwork.InRoom)
        {
            if (playerView == null || !playerView.IsMine)
                return;
        }

        // Start the attack animation.
        StartAttackAnimation();

        // Calculate damage using the player's equipped weapon.
        int damageDealt = player.BasicAttack();

        if (damageDealt <= 0)
            return;

        float range = GetCurrentAttackRange();

        // Perform the melee raycast.
        Ray ray = new Ray(
            rayOrigin.position,
            rayOrigin.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            range,
            hitLayers,
            QueryTriggerInteraction.Ignore))
        {
            _hasLastHit = true;
            _lastHitPoint = hit.point;
            _lastHitNormal = hit.normal;

            // Find an IDamageable component on the hit object
            // or one of its parents.
            IDamageable damageable =
                hit.collider.GetComponent<IDamageable>()
                ?? hit.collider.GetComponentInParent<IDamageable>();

            if (damageable != null)
            {
                // EnemyHealthTest needs the attacking player
                // for Photon ownership validation.
                EnemyHealthTest enemy =
                    damageable as EnemyHealthTest;

                if (enemy != null)
                {
                    enemy.TakeDamage(
                        damageDealt,
                        player.gameObject,
                        hit.point,
                        hit.normal
                    );
                }
                else
                {
                    // Other damageable objects use IDamageable.
                    damageable.TakeDamage(damageDealt);
                }

                Debug.Log(
                    $"Melee attack hit {hit.collider.name} " +
                    $"for {damageDealt} damage."
                );
            }
            else
            {
                Debug.Log(
                    $"Melee attack hit {hit.collider.name}, " +
                    "but it has no IDamageable component."
                );
            }
        }
        else
        {
            _hasLastHit = false;

            Debug.Log("Melee attack missed.");
        }
    }

    private float GetCurrentAttackRange()
    {
        // Uses fallbackRange for all weapons.
        // A per-weapon range can be added to WeaponDefinition later.
        return fallbackRange;
    }

    private void StartAttackAnimation()
    {
        if (_attackRoutine != null)
            StopCoroutine(_attackRoutine);

        _attackRoutine = StartCoroutine(
            AttackBoolRoutine()
        );
    }

    private IEnumerator AttackBoolRoutine()
    {
        SetAttacking(true);

        yield return new WaitForSeconds(
            attackAnimationDuration
        );

        SetAttacking(false);

        _attackRoutine = null;
    }

    private void SetAttacking(bool value)
    {
        IsAttacking = value;

        if (animator != null && animator.isActiveAndEnabled)
        {
            animator.SetBool(
                _isAttackingHash,
                value
            );
        }
    }

    private void OnDrawGizmos()
    {
        if (!drawOnlyWhenSelected)
            DrawRaycastGizmo();
    }

    private void OnDrawGizmosSelected()
    {
        if (drawOnlyWhenSelected)
            DrawRaycastGizmo();
    }

    private void DrawRaycastGizmo()
    {
        if (rayOrigin == null)
            return;

        float range = GetCurrentAttackRange();

        Vector3 origin = rayOrigin.position;

        Vector3 end =
            origin + rayOrigin.forward * range;

        Gizmos.color = rayColor;

        Gizmos.DrawLine(origin, end);
        Gizmos.DrawSphere(origin, 0.04f);

        if (_hasLastHit)
        {
            Gizmos.color = hitColor;

            Gizmos.DrawSphere(_lastHitPoint, 0.07f);

            Gizmos.DrawLine(
                _lastHitPoint,
                _lastHitPoint + _lastHitNormal * 0.25f
            );
        }
    }
}
