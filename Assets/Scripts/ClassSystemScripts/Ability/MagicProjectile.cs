using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(Collider))]
    public class MagicProjectile : MonoBehaviour
    {
        [Header("Impact & Visuals")]
        [SerializeField] private GameObject hitVfxPrefab;
        [SerializeField] private bool logDamageEvents = true;

        private int _damage;
        private DamageType _damageType;
        private Vector3 _direction = Vector3.forward;
        private float _speed = 24f;
        private LayerMask _enemyLayerMask = ~0;
        private Transform _ownerRoot;
        private bool _initialized;
        private bool _consumed;

        public DamageType Type => _damageType;
        public int Damage => _damage;

        public void Initialize(
            int damage,
            DamageType damageType,
            Vector3 direction,
            float speed,
            float lifeSeconds,
            LayerMask enemyLayerMask,
            Transform ownerRoot)
        {
            _damage = Mathf.Max(1, damage);
            _damageType = damageType;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            _speed = Mathf.Max(0f, speed);
            _enemyLayerMask = enemyLayerMask;
            _ownerRoot = ownerRoot;
            _initialized = true;

            transform.rotation = Quaternion.LookRotation(_direction);
            Destroy(gameObject, Mathf.Max(0.05f, lifeSeconds));
        }

        private void Update()
        {
            if (!_initialized || _consumed) return;
            transform.position += _direction * (_speed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleHit(other.gameObject, other.ClosestPoint(transform.position), -_direction);
        }

        private void OnCollisionEnter(Collision collision)
        {
            ContactPoint contact = collision.contactCount > 0 ? collision.GetContact(0) : default;
            Vector3 point = collision.contactCount > 0 ? contact.point : transform.position;
            Vector3 normal = collision.contactCount > 0 ? contact.normal : -_direction;
            HandleHit(collision.gameObject, point, normal);
        }

        private void HandleHit(GameObject hitObj, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (!_initialized || _consumed || hitObj == null) return;

            if (_ownerRoot != null && hitObj.transform.root == _ownerRoot)
                return;

            int layerBit = 1 << hitObj.layer;
            if ((_enemyLayerMask.value & layerBit) == 0)
                return;

            _consumed = true;

            IDamageable floatDamageable = hitObj.GetComponent<IDamageable>()
                ?? hitObj.GetComponentInParent<IDamageable>();
            IDungeonDamageable intDamageable = hitObj.GetComponent<IDungeonDamageable>()
                ?? hitObj.GetComponentInParent<IDungeonDamageable>();

            if (floatDamageable != null)
            {
                floatDamageable.TakeDamage(_damage);
                if (logDamageEvents)
                    Debug.Log($"[{name}] Hit '{hitObj.name}' for {_damage} ({_damageType}) damage.", this);
            }
            else if (intDamageable != null)
            {
                intDamageable.TakeDamage(_damage);
                if (logDamageEvents)
                    Debug.Log($"[{name}] Hit '{hitObj.name}' for {_damage} ({_damageType}) damage.", this);
            }
            else if (logDamageEvents)
            {
                Debug.LogWarning($"[{name}] Hit enemy '{hitObj.name}' on enemy layer, but no IDamageable/IDungeonDamageable found.", this);
            }

            if (hitVfxPrefab != null)
                Instantiate(hitVfxPrefab, hitPoint, Quaternion.LookRotation(hitNormal));

            Destroy(gameObject);
        }
    }
}