using UnityEngine;
using UnityEngine.Events;
namespace DungeonGame {
 public class EnemyHealth : MonoBehaviour {
  [SerializeField, Min(1)] private int maxHealth = 50;
  [SerializeField] private int currentHealth = 50;
  [SerializeField] private UnityEvent onDeath;
  public int MaxHealth => maxHealth;
  public int CurrentHealth => currentHealth;
  public bool IsDead => currentHealth <= 0;
  private void Awake() { currentHealth = Mathf.Clamp(currentHealth, 1, maxHealth); }
  public void TakeDamage(int amount) {
   if (IsDead || amount <= 0) return;
   currentHealth = Mathf.Max(0, currentHealth - amount);
   Debug.Log($"{name} took {amount} damage. HP: {currentHealth}/{maxHealth}", this);
   if (currentHealth == 0) { Debug.Log($"{name} defeated.", this); onDeath?.Invoke(); }
  }
  public void ResetHealth() { currentHealth = maxHealth; }
 }
}
