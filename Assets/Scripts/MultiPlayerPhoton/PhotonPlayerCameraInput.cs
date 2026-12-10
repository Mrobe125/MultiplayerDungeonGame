
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class PhotonPlayerCameraInput : MonoBehaviour
    {
        [Header("Player Input")]
        [SerializeField] private PlayerInput playerInput;

        [Header("Player Camera")]
        [SerializeField] private GameObject cameraRig;
        [SerializeField] private Camera playerCamera;

        private PhotonView photonView;

        private void Awake()
        {
            photonView = GetComponent<PhotonView>();
        }

        private void Start()
        {
            SetupLocalPlayer();
        }

        private void SetupLocalPlayer()
        {
            bool isLocalPlayer = photonView.IsMine;

            // Only the owning player receives input.
            if (playerInput != null)
            {
                playerInput.enabled = isLocalPlayer;
            }

            // Only the owning player activates their camera rig.
            if (cameraRig != null)
            {
                cameraRig.SetActive(isLocalPlayer);
            }

            // Explicitly control the camera component.
            if (playerCamera != null)
            {
                playerCamera.enabled = isLocalPlayer;
            }

            Debug.Log(
                $"{name}: Local Player = {isLocalPlayer}, " +
                $"Camera Enabled = {isLocalPlayer}, " +
                $"Input Enabled = {isLocalPlayer}"
            );
        }
    }
}
