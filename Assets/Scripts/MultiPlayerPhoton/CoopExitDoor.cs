using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonGame
{
    [RequireComponent(typeof(BoxCollider))]
    public class CoopExitDoor : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        private const byte PlayerEnteredEvent = 71;
        private const byte PlayerExitedEvent = 72;

        [Header("Exit Settings")]
        [SerializeField] private string nextSceneName = "Menu";
        [SerializeField] private float exitDelay = 2f;

        [Header("Testing")]
        [SerializeField] private bool singlePlayerTestMode = false;

        [Header("Trigger Settings")]
        [SerializeField] private bool requireTwoPlayers = true;

        [Header("Door Identification")]
        [SerializeField] private string doorID = "DungeonExit";

        private readonly HashSet<int> playersInside =
            new HashSet<int>();

        private BoxCollider exitTrigger;
        private bool exitStarted;
        private bool sceneLoadRequested;

        private void Awake()
        {
            exitTrigger = GetComponent<BoxCollider>();
            exitTrigger.isTrigger = true;
        }

        private void OnEnable()
        {
            PhotonNetwork.AddCallbackTarget(this);
        }

        private void OnDisable()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
        }

        // =====================================================
        // TRIGGER ENTER
        // =====================================================

        private void OnTriggerEnter(Collider other)
        {
            if (exitStarted)
                return;

            DungeonPlayer player =
                other.GetComponentInParent<DungeonPlayer>();

            if (player == null)
                return;

            PhotonView playerView =
                player.GetComponent<PhotonView>();

            if (PhotonNetwork.InRoom)
            {
                if (playerView == null || !playerView.IsMine)
                    return;

                RaiseDoorEvent(
                    PlayerEnteredEvent,
                    playerView.OwnerActorNr
                );
            }
            else
            {
                // Offline testing.
                if (singlePlayerTestMode || !requireTwoPlayers)
                {
                    BeginOfflineExit();
                }
                else
                {
                    playersInside.Add(0);
                    CheckOfflinePlayers();
                }
            }
        }

        // =====================================================
        // TRIGGER EXIT
        // =====================================================

        private void OnTriggerExit(Collider other)
        {
            if (exitStarted)
                return;

            DungeonPlayer player =
                other.GetComponentInParent<DungeonPlayer>();

            if (player == null)
                return;

            PhotonView playerView =
                player.GetComponent<PhotonView>();

            if (PhotonNetwork.InRoom)
            {
                if (playerView == null || !playerView.IsMine)
                    return;

                RaiseDoorEvent(
                    PlayerExitedEvent,
                    playerView.OwnerActorNr
                );
            }
            else
            {
                playersInside.Remove(0);
            }
        }

        // =====================================================
        // SEND PHOTON EVENT
        // =====================================================

        private void RaiseDoorEvent(byte eventCode, int actorNumber)
        {
            RaiseEventOptions options = new RaiseEventOptions
            {
                Receivers = ReceiverGroup.MasterClient
            };

            PhotonNetwork.RaiseEvent(
                eventCode,
                new object[] { doorID },
                options,
                SendOptions.SendReliable
            );
        }

        // =====================================================
        // RECEIVE PHOTON EVENTS
        // =====================================================

        public void OnEvent(EventData photonEvent)
        {
            if (!PhotonNetwork.IsMasterClient || exitStarted)
                return;

            if (photonEvent.Code != PlayerEnteredEvent &&
                photonEvent.Code != PlayerExitedEvent)
                return;

            object[] data = photonEvent.CustomData as object[];

            if (data == null || data.Length == 0)
                return;

            string receivedDoorID = data[0] as string;

            if (receivedDoorID != doorID)
                return;

            int actorNumber = photonEvent.Sender;

            if (photonEvent.Code == PlayerEnteredEvent)
            {
                if (PhotonNetwork.CurrentRoom == null ||
                    !PhotonNetwork.CurrentRoom.Players.ContainsKey(actorNumber))
                    return;

                playersInside.Add(actorNumber);

                Debug.Log(
                    $"Player {actorNumber} entered exit area. " +
                    $"({playersInside.Count}/2)"
                );

                CheckMultiplayerPlayers();
            }
            else if (photonEvent.Code == PlayerExitedEvent)
            {
                playersInside.Remove(actorNumber);

                Debug.Log(
                    $"Player {actorNumber} left exit area."
                );
            }
        }

        // =====================================================
        // CHECK PLAYERS
        // =====================================================

        private void CheckMultiplayerPlayers()
        {
            if (!PhotonNetwork.IsMasterClient || exitStarted)
                return;

            if (singlePlayerTestMode || !requireTwoPlayers)
            {
                if (playersInside.Count >= 1)
                    StartNetworkExit();

                return;
            }

            if (PhotonNetwork.CurrentRoom == null ||
                PhotonNetwork.CurrentRoom.PlayerCount != 2)
                return;

            if (playersInside.Count >= 2)
                StartNetworkExit();
        }

        private void CheckOfflinePlayers()
        {
            if (playersInside.Count >= 2)
                BeginOfflineExit();
        }

        // =====================================================
        // START EXIT
        // =====================================================

        private void StartNetworkExit()
        {
            if (!PhotonNetwork.IsMasterClient || exitStarted)
                return;

            exitStarted = true;

            Debug.Log(
                "Exit activated! Both players are ready."
            );

            Invoke(nameof(LoadNextScene), exitDelay);
        }

        private void BeginOfflineExit()
        {
            if (exitStarted)
                return;

            exitStarted = true;

            Debug.Log("Exit activated! Loading menu.");

            Invoke(nameof(LoadNextScene), exitDelay);
        }

        // =====================================================
        // LOAD MENU
        // =====================================================

        private void LoadNextScene()
        {
            if (sceneLoadRequested)
                return;

            if (!PhotonNetwork.InRoom)
            {
                sceneLoadRequested = true;
                SceneManager.LoadScene(nextSceneName);
                return;
            }

            if (!PhotonNetwork.IsMasterClient)
                return;

            if (NetworkManager.instance == null || NetworkManager.instance.photonView == null)
            {
                Debug.LogError("NetworkManager instance or PhotonView was not found!");
                return;
            }

            sceneLoadRequested = true;
            NetworkManager.instance.photonView.RPC(
                nameof(NetworkManager.ChangeScene),
                RpcTarget.All,
                nextSceneName
            );
        }

        // =====================================================
        // PLAYER DISCONNECT
        // =====================================================

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            playersInside.Remove(otherPlayer.ActorNumber);
        }
    }
}