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

            if (_photonView == null)
                _photonView = GetComponentInParent<PhotonView>();
        }

        private bool CanProcessLocalInput(InputAction.CallbackContext context)
        {
            if (!context.performed || player == null)
                return false;

            if (PhotonNetwork.InRoom && (_photonView == null || !_photonView.IsMine))
                return false;

            return true;
        }

        // Bind to Z input action (Invoke Unity Events)
        public void OnMainAbilityOne(InputAction.CallbackContext context)
        {
            if (!CanProcessLocalInput(context)) return;
            player.UseMainAbility(0);
            Debug.Log($"[{player.name}] Main Ability One used!", this);
        }

        // Bind to X input action (Invoke Unity Events)
        public void OnMainAbilityTwo(InputAction.CallbackContext context)
        {
            if (!CanProcessLocalInput(context)) return;
            player.UseMainAbility(1);
            Debug.Log($"[{player.name}] Main Ability Two used!", this);
        }

        // Bind to C input action (Invoke Unity Events)
        public void OnSpecialAbility(InputAction.CallbackContext context)
        {
            if (!CanProcessLocalInput(context)) return;
            player.UseSpecialAbility();
            Debug.Log($"[{player.name}] Special Ability used!", this);
        }
    }
}