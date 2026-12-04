using UnityEngine;
namespace DungeonGame {
 public class PlayerWeaponController : MonoBehaviour {
  [SerializeField] private DungeonPlayer player;
  [SerializeField] private EnemyTargeting enemyTargeting;
  [SerializeField] private Transform weaponSocket;
  private WeaponDefinition spawnedDefinition;
  private GameObject spawnedWeapon;
  private WeaponHitbox currentHitbox;
  public WeaponHitbox CurrentHitbox => currentHitbox;
  private void Awake() {
   if (!player) player = GetComponent<DungeonPlayer>();
   if (!enemyTargeting) enemyTargeting = GetComponent<EnemyTargeting>();
  }
  private void Start() { RefreshWeapon(); }
  private void Update() {
   if (player && player.EquippedWeapon != spawnedDefinition) RefreshWeapon();
  }
  public void RefreshWeapon() {
   if (!player) { Debug.LogError("PlayerWeaponController needs DungeonPlayer.", this); return; }
   WeaponDefinition next = player.EquippedWeapon;
   if (next == spawnedDefinition && spawnedWeapon) return;
   if (spawnedWeapon) Destroy(spawnedWeapon);
   spawnedWeapon = null; currentHitbox = null; spawnedDefinition = next;
   if (!next || !next.weaponPrefab) return;
   Transform parent = weaponSocket ? weaponSocket : transform;
   spawnedWeapon = Instantiate(next.weaponPrefab, parent);
   spawnedWeapon.transform.localPosition = Vector3.zero;
   spawnedWeapon.transform.localRotation = Quaternion.identity;
   spawnedWeapon.transform.localScale = Vector3.one;
   currentHitbox = spawnedWeapon.GetComponent<WeaponHitbox>();
   if (!currentHitbox) Debug.LogError("Weapon prefab root needs WeaponHitbox.", spawnedWeapon);
   else currentHitbox.Initialize(player, enemyTargeting);
  }
 }
}
