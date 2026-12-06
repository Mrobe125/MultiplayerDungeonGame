using UnityEngine;

public class EnemyHealthTest : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    private float _currentHealth;

    private void Awake() => _currentHealth = maxHealth;

    public void TakeDamage(float amount)
    {
        _currentHealth -= amount;
        Debug.Log($"[{name}] Hit! Took {amount} dmg. Remaining HP: {_currentHealth}/{maxHealth}", this);

        if (_currentHealth <= 0f)
        {
            Debug.Log($"[{name}] Defeated!", this);
            gameObject.SetActive(false);
        }
    }
}