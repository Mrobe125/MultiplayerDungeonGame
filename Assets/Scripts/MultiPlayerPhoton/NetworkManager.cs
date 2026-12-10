
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    public static NetworkManager instance;

    private bool isLoadingScene;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            PhotonNetwork.AutomaticallySyncScene = true;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
    }

    public void CreateRoom(string roomName)
    {
        if (PhotonNetwork.IsConnectedAndReady)
        {
            PhotonNetwork.CreateRoom(roomName);
        }
    }

    public void JoinRoom(string roomName)
    {
        if (PhotonNetwork.IsConnectedAndReady)
        {
            PhotonNetwork.JoinRoom(roomName);
        }
    }

    // =====================================================
    // NETWORK SCENE LOADING
    // =====================================================

    public void ChangeScene(string sceneName)
    {
        if (!PhotonNetwork.InRoom)
        {
            LoadOfflineScene(sceneName);
            return;
        }

        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning(
                "Only the Master Client can change the network scene."
            );
            return;
        }

        if (isLoadingScene)
        {
            Debug.LogWarning(
                "A scene transition is already in progress."
            );
            return;
        }

        isLoadingScene = true;

        Debug.Log("Photon loading scene: " + sceneName);

        PhotonNetwork.LoadLevel(sceneName);
    }

    public void LoadOfflineScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        isLoadingScene = true;

        SceneManager.LoadScene(sceneName);
    }

    // =====================================================
    // RESET SCENE LOADING STATE
    // =====================================================

    public override void OnJoinedRoom()
    {
        isLoadingScene = false;
    }

    public override void OnLeftRoom()
    {
        isLoadingScene = false;
    }
}
