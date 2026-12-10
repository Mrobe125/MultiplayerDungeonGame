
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

    // Connect to Warrior selection button.
    public void SelectWarrior()
    {
        SelectClass("Warrior", warriorPrefab);
    }

    // Connect to Wizard selection button.
    public void SelectWizard()
    {
        SelectClass("Wizard", wizardPrefab);
    }

    private void SelectClass(string className, GameObject prefab)
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning(
                "[LobbyManager] You must be in a Photon room to select a class."
            );
            return;
        }

        if (prefab == null)
        {
            Debug.LogError(
                $"[LobbyManager] The {className} prefab is not assigned."
            );
            return;
        }

        // Verify that the prefab can be loaded by Photon.
        GameObject prefabCheck =
            Resources.Load<GameObject>(prefab.name);

        if (prefabCheck == null)
        {
            Debug.LogError(
                $"[LobbyManager] {prefab.name} was not found in Resources."
            );
            return;
        }

        Hashtable properties = new Hashtable
        {
            { SelectedClassKey, className },
            { SelectedPrefabKey, prefab.name }
        };

        PhotonNetwork.LocalPlayer.SetCustomProperties(properties);

        Debug.Log(
            $"[LobbyManager] Actor {PhotonNetwork.LocalPlayer.ActorNumber} " +
            $"selected {className} ({prefab.name})."
        );
    }

    // Connect to Start Game button.
    public void StartGame(string gameSceneName)
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning(
                "[LobbyManager] Only the Master Client can start the game."
            );
            return;
        }

        if (!AreAllPlayersAssigned())
        {
            Debug.LogWarning(
                "[LobbyManager] Waiting for all players to select a class."
            );
            return;
        }

        Debug.Log(
            "[LobbyManager] All players selected their classes. " +
            "Loading gameplay scene."
        );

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
                $"[LobbyManager] Actor {targetPlayer.ActorNumber} " +
                $"selected: {targetPlayer.CustomProperties[SelectedClassKey]}"
            );
        }
    }
}
