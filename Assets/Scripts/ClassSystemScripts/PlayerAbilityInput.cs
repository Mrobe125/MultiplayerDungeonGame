using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerAbilityInput : MonoBehaviour
    {
        [SerializeField] private DungeonPlayer player;
        private PhotonView _photonView;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();

            if (player != null)
                _photonView = player.photonView;
        }

        private bool CanProcessLocalInput()
        {
            if (player == null) return false;
            if (PhotonNetwork.InRoom && _photonView != null && !_photonView.IsMine) return false;
            return true;
        }

        // Bind to Z input action (Invoke Unity Events)
        public void OnMainAbilityOne(InputAction.CallbackContext context)
        {
            CanProcessLocalInput();
            if (!context.performed || player == null) return;
            player.UseMainAbility(0);
            Debug.Log($"[{player.name}] Main Ability One used!", this);
        }

        // Bind to X input action (Invoke Unity Events)
        public void OnMainAbilityTwo(InputAction.CallbackContext context)
        {
            CanProcessLocalInput();
            if (!context.performed || player == null) return;
            player.UseMainAbility(1);
            Debug.Log($"[{player.name}] Main Ability Two used!", this);

        }

        // Bind to C input action (Invoke Unity Events)
        public void OnSpecialAbility(InputAction.CallbackContext context)
        {
            CanProcessLocalInput();
            if (!context.performed || player == null) return;
            player.UseSpecialAbility();
            Debug.Log($"[{player.name}] Special Ability used!", this);

        }
    }
}