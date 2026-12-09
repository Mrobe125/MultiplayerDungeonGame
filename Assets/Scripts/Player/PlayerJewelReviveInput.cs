using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    [RequireComponent(typeof(DungeonPlayer))]
    public class PlayerJewelReviveInput : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerInventory inventory;

        [Header("Revive Settings")]
        [SerializeField] private float reviveRadius = 10f;
        [SerializeField] private bool reviveAllInRadius = false;
        [SerializeField] private LayerMask playerSearchLayers = ~0;

        [Header("Gizmos")]
        [SerializeField] private bool drawRadiusGizmo = true;
        [SerializeField] private Color radiusColor = new Color(0.2f, 1f, 0.8f, 0.75f);

        private PhotonView _photonView;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (inventory == null)
                inventory = GetComponent<PlayerInventory>();

            _photonView = GetComponent<PhotonView>();
        }

        // Bind this to your Jewel / Revive InputAction's "performed" event
        public void OnJewelUse(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            TryUseReviveJewel();
        }

        // Can also be called directly from UI buttons or other scripts
        public bool TryUseReviveJewel()
        {
            if (player == null || inventory == null) return false;

            if (_photonView != null && PhotonNetwork.IsConnected && !_photonView.IsMine)
                return false;

            if (player.IsDead)
            {
                Debug.LogWarning($"[{name}] Cannot use Revive Jewel while downed.", this);
                return false;
            }

            if (inventory.ReviveCrystals <= 0)
            {
                Debug.Log($"[{name}] No Revive Jewels/Crystals available.", this);
                return false;
            }

            List<DungeonPlayer> candidates = FindNearbyDeadPlayers();
            if (candidates.Count == 0)
            {
                Debug.Log($"[{name}] No downed players within {reviveRadius}m.", this);
                return false;
            }

            bool revivedAny = false;

            if (reviveAllInRadius)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (inventory.ReviveCrystals <= 0) break;
                    if (player.ReviveWithCrystal(candidates[i]))
                        revivedAny = true;
                }
            }
            else
            {
                // Revive the closest downed player within radius
                DungeonPlayer closest = candidates[0];
                if (player.ReviveWithCrystal(closest))
                    revivedAny = true;
            }

            return revivedAny;
        }

        private List<DungeonPlayer> FindNearbyDeadPlayers()
        {
            Vector3 origin = transform.position;
            Collider[] colliders = Physics.OverlapSphere(origin, reviveRadius, playerSearchLayers, QueryTriggerInteraction.Collide);

            List<DungeonPlayer> deadPlayers = new List<DungeonPlayer>();
            HashSet<DungeonPlayer> seen = new HashSet<DungeonPlayer>();

            for (int i = 0; i < colliders.Length; i++)
            {
                DungeonPlayer candidate = colliders[i].GetComponent<DungeonPlayer>()
                    ?? colliders[i].GetComponentInParent<DungeonPlayer>();

                if (candidate == null || candidate == player || !candidate.IsDead)
                    continue;

                if (!seen.Add(candidate))
                    continue;

                float dist = Vector3.Distance(origin, candidate.transform.position);
                if (dist <= reviveRadius)
                    deadPlayers.Add(candidate);
            }

            deadPlayers.Sort((a, b) =>
                Vector3.Distance(origin, a.transform.position)
                    .CompareTo(Vector3.Distance(origin, b.transform.position)));

            return deadPlayers;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawRadiusGizmo) return;
            Gizmos.color = radiusColor;
            Gizmos.DrawWireSphere(transform.position, reviveRadius);
        }
    }
}