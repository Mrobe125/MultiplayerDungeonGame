using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class WizardAbilityBehavior : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private Transform movementReference;

        [Header("Blink")]
        [SerializeField] private float blinkDistance = 5f;
        [SerializeField] private LayerMask obstacleLayers = ~0;
        [SerializeField] private float skinOffset = 0.25f;

        [Header("Magic Shield")]
        [SerializeField] private GameObject shieldVisual;

        [Header("Arcane Bomb")]
        [SerializeField] private float arcaneBombRadius = 6f;
        [SerializeField] private GameObject arcaneBombVfxPrefab;

        private Vector2 _moveInput;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (characterController == null)
                characterController = GetComponent<CharacterController>();

            if (movementReference == null)
                movementReference = Camera.main != null ? Camera.main.transform : transform;

            if (shieldVisual != null)
                shieldVisual.SetActive(false);
        }

        // Bind to Move InputAction (Vector2) for directional Blink
        public void OnMove(InputAction.CallbackContext context)
        {
            _moveInput = context.ReadValue<Vector2>();
        }

        public void Execute(AbilityDefinition ability)
        {
            if (ability == null || player == null) return;

            switch (ability.effect)
            {
                case AbilityEffect.Blink:
                    float dist = ability.powerMultiplier > 0f
                        ? blinkDistance * ability.powerMultiplier
                        : blinkDistance;
                    ExecuteBlink(dist);
                    break;

                case AbilityEffect.MagicShield:
                    if (shieldVisual != null)
                        shieldVisual.SetActive(true);
                    break;

                case AbilityEffect.ArcaneBomb:
                    ExecuteArcaneBomb(ability);
                    break;
            }
        }

        public void SetShieldVisualActive(bool active)
        {
            if (shieldVisual != null)
                shieldVisual.SetActive(active);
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
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, desiredDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                return Mathf.Max(0f, hit.distance - skinOffset);
            }
            return desiredDistance;
        }

        private void ExecuteBlink(float distance)
        {
            Vector3 dir = GetInputWorldDirection();
            float clearDist = GetClearDistance(dir, distance);
            Vector3 delta = dir * clearDist;

            if (characterController != null && characterController.enabled)
                characterController.Move(delta);
            else
                transform.position += delta;
        }

        private void ExecuteArcaneBomb(AbilityDefinition ability)
        {
            if (arcaneBombVfxPrefab != null)
                Instantiate(arcaneBombVfxPrefab, transform.position, Quaternion.identity);

            float multiplier = ability.powerMultiplier > 0f ? ability.powerMultiplier : 2f;
            int damage = Mathf.Max(1, Mathf.RoundToInt(player.BasicAttack() * multiplier));

            Collider[] hits = Physics.OverlapSphere(transform.position, arcaneBombRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                GameObject hitObj = hits[i].gameObject;
                if (hitObj == gameObject || hitObj.transform.IsChildOf(transform))
                    continue;

                IDamageable floatDamageable = hitObj.GetComponent<IDamageable>()
                    ?? hitObj.GetComponentInParent<IDamageable>();
                if (floatDamageable != null)
                {
                    floatDamageable.TakeDamage(damage);
                    continue;
                }

                IDungeonDamageable intDamageable = hitObj.GetComponent<IDungeonDamageable>()
                    ?? hitObj.GetComponentInParent<IDungeonDamageable>();
                if (intDamageable != null)
                {
                    intDamageable.TakeDamage(damage);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, arcaneBombRadius);
        }
    }
}