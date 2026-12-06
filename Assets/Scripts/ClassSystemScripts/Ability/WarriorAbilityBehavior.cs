using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class WarriorAbilityBehavior : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private Rigidbody rb;
        [SerializeField] private Transform movementReference;

        [Header("Charge")]
        [SerializeField] private float chargeDistance = 6f;
        [SerializeField] private float chargeDuration = 0.2f;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [SerializeField] private float skinOffset = 0.25f;

        [Header("Taunt")]
        [SerializeField] private float tauntRadius = 10f;
        [SerializeField] private float defaultTauntDuration = 5f;

        [Header("Berserk")]
        [SerializeField] private float berserkAttackSpeedMultiplier = 1.35f;

        private Vector2 _moveInput;
        private Coroutine _chargeRoutine;

        public float AttackSpeedMultiplier =>
            (player != null && player.BerserkDamageMultiplier > 1f) ? berserkAttackSpeedMultiplier : 1f;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (rb == null)
                rb = GetComponent<Rigidbody>();

            if (movementReference == null)
                movementReference = Camera.main != null ? Camera.main.transform : transform;
        }

        // Bind to Move InputAction (Vector2) for directional Charge
        public void OnMove(InputAction.CallbackContext context)
        {
            _moveInput = context.ReadValue<Vector2>();
        }

        public void Execute(AbilityDefinition ability)
        {
            if (ability == null || player == null) return;

            switch (ability.effect)
            {
                case AbilityEffect.Charge:
                    float dist = ability.powerMultiplier > 0f
                        ? chargeDistance * ability.powerMultiplier
                        : chargeDistance;
                    StartCharge(dist);
                    break;

                case AbilityEffect.Taunt:
                    float duration = ability.durationSeconds > 0f
                        ? ability.durationSeconds
                        : defaultTauntDuration;
                    TauntTarget.TauntAllInRadius(transform.position, tauntRadius, player, duration);
                    break;

                case AbilityEffect.Berserk:
                    // Damage multiplier and duration timer are handled on DungeonPlayer;
                    // read AttackSpeedMultiplier from this script for attack speed.
                    break;
            }
        }

        private Vector3 GetInputWorldDirection()
        {
            if (_moveInput.sqrMagnitude < 0.01f)
            {
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                return fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;
            }

            Vector3 forward = movementReference != null ? movementReference.forward : transform.forward;
            Vector3 right = movementReference != null ? movementReference.right : transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 dir = forward * _moveInput.y + right * _moveInput.x;
            return dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
        }

        private float GetClearDistance(Vector3 direction, float desiredDistance)
        {
            Vector3 startPos = rb != null ? rb.position : transform.position;
            Vector3 origin = startPos + Vector3.up * 0.5f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, desiredDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                return Mathf.Max(0f, hit.distance - skinOffset);
            }
            return desiredDistance;
        }

        private void StartCharge(float distance)
        {
            if (_chargeRoutine != null)
                StopCoroutine(_chargeRoutine);

            Vector3 dir = GetInputWorldDirection();
            float clearDist = GetClearDistance(dir, distance);
            _chargeRoutine = StartCoroutine(ChargeRoutine(dir, clearDist, chargeDuration));
        }

        private IEnumerator ChargeRoutine(Vector3 direction, float distance, float duration)
        {
            float elapsed = 0f;
            float movedSoFar = 0f;
            float safeDuration = Mathf.Max(0.02f, duration);

            while (elapsed < safeDuration && movedSoFar < distance)
            {
                yield return new WaitForFixedUpdate();

                elapsed += Time.fixedDeltaTime;
                float targetTotal = Mathf.Lerp(0f, distance, Mathf.Clamp01(elapsed / safeDuration));
                float step = targetTotal - movedSoFar;
                movedSoFar = targetTotal;

                Vector3 delta = direction * step;
                if (rb != null)
                    rb.MovePosition(rb.position + delta);
                else
                    transform.position += delta;
            }

            _chargeRoutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, tauntRadius);
        }
    }
}