using UnityEngine;

namespace DungeonGame
{
    public class MagicProjectile : MonoBehaviour
    {
        [Header("Impact & Visuals")]
        [SerializeField] private GameObject hitVfxPrefab;
        [SerializeField] private bool destroyOnAnyNonCasterHit = true;

        private int _damage;
        private DamageType _damageType;
        private Vector3 _direction = Vector3.forward;
        private float _speed = 22f;
        private LayerMask _hitLayers = ~0;
        private Transform _ownerRoot;
        private bool _initialized;
        private bool _consumed;

        public DamageType Type => _damageType;

        public void Initialize(
            int damage,
            DamageType damageType,
            Vector3 direction,
            float speed,
            float lifeSeconds,
            LayerMask hitLayers,
            Transform ownerRoot)
        {
            _damage = Mathf.Max(0, damage);
            _damageType = damageType;
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            _speed = Mathf.Max(0f, speed);
            _hitLayers = hitLayers;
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
            HandleHit(other.gameObject, other.ClosestPoint(transform.position), transform.up);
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

            int layerMaskBit = 1 << hitObj.layer;
            if ((_hitLayers.value & layerMaskBit) == 0)
                return;

            IDamageable floatDamageable = hitObj.GetComponent<IDamageable>()
                ?? hitObj.GetComponentInParent<IDamageable>();
            IDungeonDamageable intDamageable = hitObj.GetComponent<IDungeonDamageable>()
                ?? hitObj.GetComponentInParent<IDungeonDamageable>();

            bool dealtDamage = false;
            if (floatDamageable != null)
            {
                floatDamageable.TakeDamage(_damage);
                dealtDamage = true;
            }
            else if (intDamageable != null)
            {
                intDamageable.TakeDamage(_damage);
                dealtDamage = true;
            }

            if (dealtDamage || destroyOnAnyNonCasterHit)
            {
                _consumed = true;
                if (hitVfxPrefab != null)
                    Instantiate(hitVfxPrefab, hitPoint, Quaternion.LookRotation(hitNormal));
                Destroy(gameObject);
            }
        }
    }
}