
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    public class PlayerRaycastInteractor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private DungeonPlayer player;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private TMP_Text interactionPrompt;
        private PhotonView _photonView;

        [Header("Raycast Settings")]
        [SerializeField] private float interactDistance = 3f;
        [SerializeField] private LayerMask interactableLayers;

        private IInteractable currentInteractable;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<DungeonPlayer>();

            if (playerCamera == null)
                playerCamera = Camera.main;

            if (player != null)
                _photonView = player.photonView;
            if (_photonView == null)
                _photonView = GetComponentInParent<PhotonView>();

            UpdatePrompt("");
        }

        private void Update()
        {
            CheckForInteractable();
        }

        private void CheckForInteractable()
        {
            currentInteractable = null;

            if (playerCamera == null || player == null)
            {
                UpdatePrompt("");
                return;
            }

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
                UpdatePrompt("");
                return;
            }

            MonoBehaviour[] components =
                hit.collider.GetComponentsInParent<MonoBehaviour>();

            foreach (MonoBehaviour component in components)
            {
                if (component is IInteractable interactable)
                {
                    currentInteractable = interactable;

                    UpdatePrompt(
                        interactable.GetInteractionPrompt(player)
                    );

                    return;
                }
            }

            UpdatePrompt("");
        }

        // Connect to the Interact Input Action.
        public void OnInteract(InputAction.CallbackContext context)
        {
            Debug.Log($"Interact event received: {context.phase}");


            if (!context.performed)
                return;

            if (PhotonNetwork.InRoom && (_photonView == null || !_photonView.IsMine))
                return;

            Debug.Log("Interact button performed!");

            if (currentInteractable == null)
            {
                Debug.LogWarning("No interactable object detected!");
                return;
            }

            Debug.Log($"Interacting with: {currentInteractable}");

            bool success = currentInteractable.Interact(player);

            Debug.Log($"Interaction result: {success}");

            CheckForInteractable();

        }

        private void UpdatePrompt(string message)
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.text = message;
                interactionPrompt.gameObject.SetActive(
                    !string.IsNullOrEmpty(message)
                );
            }
        }

        private void OnDisable()
        {
            currentInteractable = null;
            UpdatePrompt("");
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
