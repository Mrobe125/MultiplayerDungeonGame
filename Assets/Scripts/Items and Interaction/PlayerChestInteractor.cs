
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerChestInteractor : MonoBehaviour
    {
        private ChestInteract nearbyChest;
        private DungeonPlayer player;

        private void Awake()
        {
            player = GetComponent<DungeonPlayer>();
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
            if (!context.performed)
                return;

            if (nearbyChest == null)
                return;

            nearbyChest.Interact(player);
        }
    }
}
