
using Photon.Pun;
using UnityEngine;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class PhotonLocalPlayerSetup : MonoBehaviour
    {
        [Header("Local Player Camera")]
        [SerializeField] private Camera[] playerCameras;
        [SerializeField] private AudioListener[] audioListeners;

        [Header("Local Player Controls")]
        [Tooltip("Add movement, attack, interaction, and input scripts here.")]
        [SerializeField] private Behaviour[] localOnlyBehaviours;

        private PhotonView photonView;

        private void Awake()
        {
            photonView = GetComponent<PhotonView>();
        }

        private void Start()
        {
            bool isLocalPlayer = photonView.IsMine;

            // Only the owning player can use this camera.
            foreach (Camera playerCamera in playerCameras)
            {
                if (playerCamera != null)
                    playerCamera.enabled = isLocalPlayer;
            }

            // Only the owning player can hear through this AudioListener.
            foreach (AudioListener listener in audioListeners)
            {
                if (listener != null)
                    listener.enabled = isLocalPlayer;
            }

            // Only the owning player gets gameplay controls.
            foreach (Behaviour behaviour in localOnlyBehaviours)
            {
                if (behaviour != null)
                    behaviour.enabled = isLocalPlayer;
            }

            Debug.Log(
                $"{gameObject.name}: Local Player = {isLocalPlayer}"
            );
        }
    }
}
