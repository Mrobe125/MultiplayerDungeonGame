
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PotionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private PlayerInventory inventory;
        private PhotonView _photonView;

        [Header("Potion Values")]
        [SerializeField, Min(1)] private int healthRestoreAmount = 50;
        [SerializeField, Min(1)] private int manaRestoreAmount = 40;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (inventory == null)
                inventory = GetComponent<PlayerInventory>();

            if (player != null)
                _photonView = player.photonView;
            if (_photonView == null)
                _photonView = GetComponentInParent<PhotonView>();
        }

        private bool CanUsePotion(InputAction.CallbackContext context)
        {
            if (!context.performed || player == null || inventory == null)
                return false;

            if (PhotonNetwork.InRoom && (_photonView == null || !_photonView.IsMine))
                return false;

            return true;
        }

        public void OnHealthPotionUse(
            InputAction.CallbackContext context)
        {
            if (!context.performed) return;

            UseHealthPotion();
        }

        public void OnManaPotionUse(
            InputAction.CallbackContext context)
        {
            if (!context.performed) return;

            UseManaPotion();
        }

        public bool UseHealthPotion()
        {
            if (player == null || inventory == null)
                return false;

            if (player.CurrentHP >= player.MaxHP)
            {
                Debug.Log("Health is already full.");
                return false;
            }

            if (!inventory.TryUseHealthPotion())
            {
                Debug.Log("No Health Potions available.");
                return false;
            }

            player.Heal(healthRestoreAmount);

            Debug.Log(
                $"Used Health Potion. HP: {player.CurrentHP}/{player.MaxHP}"
            );

            return true;
        }

        public bool UseManaPotion()
        {
            if (player == null || inventory == null)
                return false;

            if (player.CurrentMP >= player.MaxMP)
            {
                Debug.Log("Mana is already full.");
                return false;
            }

            if (!inventory.TryUseManaPotion())
            {
                Debug.Log("No Mana Potions available.");
                return false;
            }

            player.RestoreMana(manaRestoreAmount);

            Debug.Log(
                $"Used Mana Potion. MP: {player.CurrentMP}/{player.MaxMP}"
            );

            return true;
        }
    }
}
