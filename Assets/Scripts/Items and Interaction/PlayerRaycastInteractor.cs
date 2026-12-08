
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerRaycastInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private Camera playerCamera;

        [Header("Raycast Settings")]
        [SerializeField] private float interactDistance = 3f;
        [SerializeField] private LayerMask interactableLayers;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (playerCamera == null)
                playerCamera = Camera.main;
        }

        // Connect this method to the Interact Input Action.
        public void OnInteract(InputAction.CallbackContext context)
        {
            if (!context.performed)
                return;

            TryInteract();
        }

        private void TryInteract()
        {
            if (playerCamera == null || player == null)
                return;

            Ray ray = new Ray(
                playerCamera.transform.position,
                playerCamera.transform.forward
            );

            if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactDistance,
                interactableLayers,
                QueryTriggerInteraction.Ignore))
            {
                return;
            }

            MonoBehaviour[] components =
                hit.collider.GetComponentsInParent<MonoBehaviour>();

            foreach (MonoBehaviour component in components)
            {
                if (component is IInteractable interactable)
                {
                    interactable.Interact(player);
                    return;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Camera cam = playerCamera != null
                ? playerCamera
                : Camera.main;

            if (cam == null)
                return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(
                cam.transform.position,
                cam.transform.forward * interactDistance
            );
        }
    }
}
