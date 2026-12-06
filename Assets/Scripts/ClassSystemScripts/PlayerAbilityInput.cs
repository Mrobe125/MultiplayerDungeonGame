using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerAbilityInput : MonoBehaviour
    {
        [SerializeField] private DungeonPlayer player;

        private void Awake()
        {
            if (player == null)
                player = GetComponentInParent<DungeonPlayer>();
        }

        // Bind to Z input action (Invoke Unity Events)
        public void OnMainAbilityOne(InputAction.CallbackContext context)
        {
            if (!context.performed || player == null) return;
            player.UseMainAbility(0);
            Debug.Log($"[{player.name}] Main Ability One used!", this);
        }

        // Bind to X input action (Invoke Unity Events)
        public void OnMainAbilityTwo(InputAction.CallbackContext context)
        {
            if (!context.performed || player == null) return;
            player.UseMainAbility(1);
            Debug.Log($"[{player.name}] Main Ability Two used!", this);

        }

        // Bind to C input action (Invoke Unity Events)
        public void OnSpecialAbility(InputAction.CallbackContext context)
        {
            if (!context.performed || player == null) return;
            player.UseSpecialAbility();
            Debug.Log($"[{player.name}] Special Ability used!", this);

        }
    }
}