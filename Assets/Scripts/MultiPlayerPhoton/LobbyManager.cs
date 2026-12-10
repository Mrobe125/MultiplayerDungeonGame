
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    [Header("Class Prefabs - Must Be Inside Resources")]
    [SerializeField] private GameObject warriorPrefab;
    [SerializeField] private GameObject wizardPrefab;

    private const string SelectedClassKey = "SelectedClass";
    private const string SelectedPrefabKey = "SelectedPrefab";

    private void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    // Connect this method to the Warrior button.
    public void SelectWarrior()
    {
        SelectClass("Warrior", warriorPrefab);
    }

    // Connect this method to the Wizard button.
    public void SelectWizard()
    {
        SelectClass("Wizard", wizardPrefab);
    }

    private void SelectClass(string className, GameObject prefab)
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("You must be in a Photon room to select a class.");
            return;
        }

        if (prefab == null)
        {
            Debug.LogError($"The {className} prefab has not been assigned!");
            return;
        }

        Hashtable properties = new Hashtable
        {
            { SelectedClassKey, className },
            { SelectedPrefabKey, prefab.name }
        };

        PhotonNetwork.LocalPlayer.SetCustomProperties(properties);

        Debug.Log(
            $"Player {PhotonNetwork.LocalPlayer.ActorNumber} selected {className}."
        );
    }

    // Connect this method to your Start Game button.
    public void StartGame(string gameSceneName)
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("Only the Master Client can start the game.");
            return;
        }

        if (!AreAllPlayersAssigned())
        {
            Debug.LogWarning(
                "Waiting for every player to select a class."
            );
            return;
        }

        PhotonNetwork.LoadLevel(gameSceneName);
    }

    private bool AreAllPlayersAssigned()
    {
        if (PhotonNetwork.CurrentRoom == null)
            return false;

        foreach (Player player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (!player.CustomProperties.TryGetValue(
                    SelectedClassKey, out object classValue))
                return false;

            if (!player.CustomProperties.TryGetValue(
                    SelectedPrefabKey, out object prefabValue))
                return false;

            if (classValue == null || prefabValue == null)
                return false;

            if (string.IsNullOrEmpty(classValue.ToString()) ||
                string.IsNullOrEmpty(prefabValue.ToString()))
                return false;
        }

        return true;
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        Hashtable changedProps)
    {
        if (changedProps.ContainsKey(SelectedClassKey))
        {
            Debug.Log(
                $"Player {targetPlayer.ActorNumber} selected: " +
                targetPlayer.CustomProperties[SelectedClassKey]
            );
        }
    }
}
