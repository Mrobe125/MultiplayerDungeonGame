
using UnityEngine;
using Photon.Pun;

namespace DungeonGame
{
    [RequireComponent(typeof(PhotonView))]
    public class PhotonLocalPlayerSetup : MonoBehaviour,
        IPunInstantiateMagicCallback
    {
        [Header("Local Player Camera")]
        [SerializeField] private Camera[] playerCameras;
        [SerializeField] private AudioListener[] audioListeners;

        [Header("Local Player Controls")]
        [Tooltip("Add movement, attack, interaction, and input scripts here.")]
        [SerializeField] private Behaviour[] localOnlyBehaviours;

        private PhotonView photonView;
        private bool setupComplete;

        private void Awake()
        {
            photonView = GetComponent<PhotonView>();
        }

        private void Start()
        {
            SetupLocalPlayer();
        }

        // Called by Photon after network instantiation.
        public void OnPhotonInstantiate(PhotonMessageInfo info)
        {
            SetupLocalPlayer();
        }

        private void SetupLocalPlayer()
        {
            if (setupComplete)
                return;

            if (photonView == null)
                photonView = GetComponent<PhotonView>();

            if (photonView == null)
            {
                Debug.LogError(
                    $"{name}: PhotonView was not found!",
                    this
                );
                return;
            }

            bool isLocalPlayer = photonView.IsMine;

            // CAMERA
            foreach (Camera playerCamera in playerCameras)
            {
                if (playerCamera != null)
                    playerCamera.enabled = isLocalPlayer;
            }

            // AUDIO
            foreach (AudioListener listener in audioListeners)
            {
                if (listener != null)
                    listener.enabled = isLocalPlayer;
            }

            // LOCAL PLAYER CONTROLS
            foreach (Behaviour behaviour in localOnlyBehaviours)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = isLocalPlayer;

                    Debug.Log(
                        $"{name}: {behaviour.GetType().Name} " +
                        $"Enabled = {isLocalPlayer}"
                    );
                }
            }

            setupComplete = true;

            Debug.Log(
                $"{name}: Local Player = {isLocalPlayer}, " +
                $"Actor Number = {photonView.OwnerActorNr}, " +
                $"Photon View ID = {photonView.ViewID}"
            );
        }
    }
}
