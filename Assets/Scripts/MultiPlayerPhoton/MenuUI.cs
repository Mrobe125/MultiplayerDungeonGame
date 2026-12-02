using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;

public class MenuUI : MonoBehaviourPunCallbacks
{
    [Header("Screens")]
    public GameObject mainScreen;
    public GameObject lobbyScreen;
    public GameObject settingsScreen;

    [Header("Main Screen")]
    public Button createRoomButton;
    public Button joinRoomButton;
    public Animator warningAnim;
    public TextMeshProUGUI warning;

    [Header("Lobby Screen")]
    public TextMeshProUGUI playerListText;
    public Button startGameButton;
    public TextMeshProUGUI lobbyNameText;

    private void Start()
    {
        createRoomButton.interactable = false;
        joinRoomButton.interactable = false;
    }

    public override void OnConnectedToMaster()
    {
        createRoomButton.interactable = true;
        joinRoomButton.interactable = true;
    }

    public void OnPlayerNameUpdate(TMP_InputField playerNameInput)
    {
        PhotonNetwork.NickName = playerNameInput.text;
    }

    public void SetScreen(GameObject screen)
    {
        mainScreen.SetActive(false);
        lobbyScreen.SetActive(false);
        settingsScreen.SetActive(false);
        screen.SetActive(true);
    }

    public void OnCreateRoomButton(TMP_InputField roomNameInput)
    {
        if (roomNameInput.text == string.Empty)
        {
            warningAnim.Play("warning", -1, 0f);
            warning.text = "Room Name is required before joining or creating a room.";
            return;
        }

        if(PhotonNetwork.NickName == string.Empty)
        {
            warningAnim.Play("warning", -1, 0f);
            warning.text = "Player Name is required before joining or creating a room.";
            return;
        }

        NetworkManager.instance.CreateRoom(roomNameInput.text);
        lobbyNameText.text = roomNameInput.text;
    }

    public void OnJoinRoomButton(TMP_InputField roomNameInput)
    {
        if (roomNameInput.text == string.Empty)
        {
            warningAnim.Play("warning", -1, 0f);
            warning.text = "Room Name is required before joining or creating a room.";
            return;
        }

        if (PhotonNetwork.NickName == string.Empty)
        {
            warningAnim.Play("warning", -1, 0f);
            warning.text = "Player Name is required before joining or creating a room.";
            return;
        }

        NetworkManager.instance.JoinRoom(roomNameInput.text);
        lobbyNameText.text = roomNameInput.text;
    }

    public void OnQuitToDesktop()
    {
        Application.Quit();
        Debug.Log("Application Quit");
    }

    #region Lobby Setup

    [PunRPC]
    public void UpdateLobbyUI()
    {
        playerListText.text = "";
        foreach (Player player in PhotonNetwork.PlayerList)
        {
            playerListText.text += player.NickName + "\n";
        }

        startGameButton.interactable = PhotonNetwork.IsMasterClient;
    }

    public override void OnJoinedRoom()
    {
        SetScreen(lobbyScreen);
        photonView.RPC("UpdateLobbyUI", RpcTarget.All);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        UpdateLobbyUI();
    }

    public void OnLeaveLobbyButton()
    {
        PhotonNetwork.LeaveRoom();
        SetScreen(mainScreen);
    }

    public void OnStartGameButton()
    {
        LobbyManager lobbyManager = FindAnyObjectByType<LobbyManager>();
        if (lobbyManager != null)
        {
            lobbyManager.StartGame("DungeonGeneratorScene");
        }
        else
        {
            NetworkManager.instance.photonView.RPC("ChangeScene", RpcTarget.All, "DungeonGeneratorScene");
        }
    }

    #endregion
}