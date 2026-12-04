using System.Collections.Generic;
using UnityEngine;
namespace DungeonGame {
 [RequireComponent(typeof(Collider), typeof(Rigidbody))]
 public class WeaponHitbox : MonoBehaviour {
  [SerializeField] private LayerMask enemyLayers;
  [SerializeField] private bool onlyHitLockedTarget = true;
  private Collider hitCollider;
  private DungeonPlayer player;
  private EnemyTargeting targeting;
  private bool damageWindowOpen;
  private readonly HashSet<EnemyHealth> hitThisSwing = new HashSet<EnemyHealth>();
  private void Awake() { SetupPhysics(); }
  private void SetupPhysics() {
   hitCollider = GetComponent<Collider>();
   hitCollider.isTrigger = true; hitCollider.enabled = false;
   Rigidbody body = GetComponent<Rigidbody>();
   body.isKinematic = true; body.useGravity = false;
  }
  public void Initialize(DungeonPlayer owner, EnemyTargeting enemyTargeting) {
   player = owner; targeting = enemyTargeting;
   if (!hitCollider) SetupPhysics();
  }
  public void BeginDamageWindow() {
   if (!hitCollider) SetupPhysics();
   hitThisSwing.Clear(); damageWindowOpen = true; hitCollider.enabled = true;
  }
  public void EndDamageWindow() {
   damageWindowOpen = false;
   if (hitCollider) hitCollider.enabled = false;
  }
  private void OnTriggerEnter(Collider other) {
   if (!damageWindowOpen || !player) return;
   EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
   if (!enemy || enemy.IsDead || (enemyLayers.value & (1 << enemy.gameObject.layer)) == 0) return;
   if (onlyHitLockedTarget && targeting && targeting.CurrentTarget && targeting.CurrentTarget != enemy) return;
   if (!hitThisSwing.Add(enemy)) return;
   enemy.TakeDamage(player.BasicAttack());
  }
  private void OnDisable() { damageWindowOpen = false; if (hitCollider) hitCollider.enabled = false; }
 }
}
