
using UnityEngine;

namespace DungeonGame
{
    public class Projectile : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 15f;
        [SerializeField] private float lifetime = 5f;

        private int damage;
        private DamageType damageType;
        private GameObject owner;

        public void Initialize(
            int projectileDamage,
            DamageType type,
            GameObject projectileOwner)
        {
            damage = projectileDamage;
            damageType = type;
            owner = projectileOwner;

            Destroy(gameObject, lifetime);
        }

        private void Update()
        {
            transform.position += transform.forward * speed * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Prevent hitting the player who fired it.
            if (owner != null && other.transform.root.gameObject == owner)
                return;

            // Look for a target with a health component.
            EnemyHealthTest enemy = other.GetComponentInParent<EnemyHealthTest>();

            if (enemy != null)
            {
                enemy.TakeDamage(damage);

                Debug.Log(
                    $"Projectile hit {other.name} for {damage} {damageType} damage."
                );
            }

            // Destroy projectile on collision.
            Destroy(gameObject);
        }
    }
}
