
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerChestInteractor : MonoBehaviour
    {
        private ChestInteract nearbyChest;
        private DungeonPlayer player;
        private PhotonView _photonView;

        private void Awake()
        {
            player = GetComponent<DungeonPlayer>();

            player = GetComponent<DungeonPlayer>();
            if (player != null)
                _photonView = player.photonView;
            if (_photonView == null)
                _photonView = GetComponentInParent<PhotonView>();
        }

        private void OnTriggerEnter(Collider other)
        {
            ChestInteract chest =
                other.GetComponentInParent<ChestInteract>();

            //if (chest != null && !chest.IsOpened)
            //{
            //    nearbyChest = chest;
            //    Debug.Log("Press Interact to open chest.");
            //}
        }

        private void OnTriggerExit(Collider other)
        {
            ChestInteract chest =
                other.GetComponentInParent<ChestInteract>();

            if (chest != null && nearbyChest == chest)
                nearbyChest = null;
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            if (!context.performed || nearbyChest == null)
                return;

            if (PhotonNetwork.InRoom && (_photonView == null || !_photonView.IsMine))
                return;

            if (nearbyChest == null)
                return;

            nearbyChest.Interact(player);
        }
    }
}
