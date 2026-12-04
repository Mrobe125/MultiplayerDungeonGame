using System.Collections.Generic;
using UnityEngine;
namespace DungeonGame {
 public class EnemyTargeting : MonoBehaviour {
  [SerializeField] private LayerMask enemyLayer;
  [SerializeField, Min(0.1f)] private float targetRange = 15f;
  [SerializeField] private Transform searchOrigin;
  private readonly List<EnemyHealth> targets = new List<EnemyHealth>();
  public EnemyHealth CurrentTarget { get; private set; }
  private void Awake() { if (!searchOrigin) searchOrigin = transform; }
  public void SelectNextTarget() {
   RefreshTargets();
   if (targets.Count == 0) { CurrentTarget = null; Debug.Log("No enemies in range.", this); return; }
   int index = targets.IndexOf(CurrentTarget);
   CurrentTarget = targets[(index + 1) % targets.Count];
   Debug.Log("Target locked: " + CurrentTarget.name, CurrentTarget);
  }
  public void SelectNearestTarget() {
   RefreshTargets(); CurrentTarget = targets.Count > 0 ? targets[0] : null;
  }
  public void ClearTarget() { CurrentTarget = null; }
  private void RefreshTargets() {
   targets.Clear();
   Vector3 origin = searchOrigin ? searchOrigin.position : transform.position;
   Collider[] hits = Physics.OverlapSphere(origin, targetRange, enemyLayer, QueryTriggerInteraction.Collide);
   HashSet<EnemyHealth> unique = new HashSet<EnemyHealth>();
   foreach (Collider hit in hits) {
    EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
    if (!enemy || enemy.IsDead || (enemyLayer.value & (1 << enemy.gameObject.layer)) == 0) continue;
    if (unique.Add(enemy)) targets.Add(enemy);
   }
   targets.Sort((a,b) => (a.transform.position-origin).sqrMagnitude.CompareTo((b.transform.position-origin).sqrMagnitude));
   if (CurrentTarget && (!targets.Contains(CurrentTarget) || CurrentTarget.IsDead)) CurrentTarget = null;
  }
  private void OnDrawGizmosSelected() {
   Transform origin = searchOrigin ? searchOrigin : transform;
   Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(origin.position, targetRange);
   if (CurrentTarget) { Gizmos.color = Color.red; Gizmos.DrawLine(origin.position, CurrentTarget.transform.position); }
  }
 }
}
