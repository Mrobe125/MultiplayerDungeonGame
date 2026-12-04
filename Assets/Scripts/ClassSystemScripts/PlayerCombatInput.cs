using UnityEngine;
using UnityEngine.InputSystem;
namespace DungeonGame {
 [RequireComponent(typeof(PlayerInput))]
 public class PlayerCombatInput : MonoBehaviour {
  [SerializeField] private string attackActionName = "Attack";
  [SerializeField] private string nextTargetActionName = "TargetNext";
  [SerializeField] private Animator animator;
  [SerializeField] private PlayerWeaponController weaponController;
  [SerializeField] private EnemyTargeting enemyTargeting;
  [SerializeField] private string attackingBoolName = "IsAttacking";
  private PlayerInput playerInput;
  private bool isAttacking;
  private void Awake() {
   playerInput = GetComponent<PlayerInput>();
   if (!animator) animator = GetComponentInChildren<Animator>();
   if (!weaponController) weaponController = GetComponent<PlayerWeaponController>();
   if (!enemyTargeting) enemyTargeting = GetComponent<EnemyTargeting>();
  }
  private void OnEnable() {
   if (!playerInput) playerInput = GetComponent<PlayerInput>();
   if (playerInput) playerInput.onActionTriggered += OnActionTriggered;
  }
  private void OnDisable() { if (playerInput) playerInput.onActionTriggered -= OnActionTriggered; }
  private void OnActionTriggered(InputAction.CallbackContext context) {
   if (!context.performed) return;
   if (context.action.name == attackActionName) TryAttack();
   else if (context.action.name == nextTargetActionName && enemyTargeting) enemyTargeting.SelectNextTarget();
  }
  private void TryAttack() {
   if (isAttacking || !animator) return;
   isAttacking = true;
   animator.SetBool(attackingBoolName, true);
  }
  // Add as Animation Events on the player Animator's attack clip.
  public void Animation_BeginWeaponDamage() {
   if (weaponController && weaponController.CurrentHitbox) weaponController.CurrentHitbox.BeginDamageWindow();
  }
  public void Animation_EndWeaponDamage() {
   if (weaponController && weaponController.CurrentHitbox) weaponController.CurrentHitbox.EndDamageWindow();
  }
  public void Animation_AttackFinished() {
   Animation_EndWeaponDamage(); isAttacking = false;
   if (animator) animator.SetBool(attackingBoolName, false);
  }
  public void CancelAttack() { Animation_AttackFinished(); }
 }
}
