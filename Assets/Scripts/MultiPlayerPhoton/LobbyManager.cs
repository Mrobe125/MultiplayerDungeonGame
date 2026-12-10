using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using ExitGames.Client.Photon;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    [Header("Available Prefabs (Must be inside Resources/ folder)")]
    [SerializeField] private GameObject warriorRoguePrefab;
    [SerializeField] private GameObject wizardPrefab;

    [Header("Class Selection Buttons (Optional)")]
    [SerializeField] private Button warriorRogueButton;
    [SerializeField] private Button wizardButton;

    private string selectedPrefabName;

    private void Awake()
    {
        if (warriorRogueButton != null)
            warriorRogueButton.onClick.AddListener(SelectWarriorRogueClass);

        if (wizardButton != null)
            wizardButton.onClick.AddListener(SelectWizardClass);
    }

    private void OnDestroy()
    {
        if (warriorRogueButton != null)
            warriorRogueButton.onClick.RemoveListener(SelectWarriorRogueClass);

        if (wizardButton != null)
            wizardButton.onClick.RemoveListener(SelectWizardClass);
    }

    public override void OnJoinedRoom()
    {
        // Assign a default prefab on room join so AssignedPrefab is always present,
        // or apply an earlier selection if one was already chosen.
        if (!string.IsNullOrEmpty(selectedPrefabName))
        {
            SetAssignedPrefabProperty(selectedPrefabName);
            return;
        }

        GameObject defaultPrefab = warriorRoguePrefab != null ? warriorRoguePrefab : wizardPrefab;
        if (defaultPrefab == null)
        {
            Debug.LogError("[LobbyManager] No Warrior/Rogue or Wizard prefab assigned in the Inspector!");
            return;
        }

        SetAssignedPrefabProperty(defaultPrefab.name);
    }

    public void SelectWarriorRogueClass()
    {
        AssignPrefab(warriorRoguePrefab, "Warrior/Rogue");
    }

    public void SelectWizardClass()
    {
        AssignPrefab(wizardPrefab, "Wizard");
    }

    private void AssignPrefab(GameObject targetPrefab, string classLabel)
    {
        if (targetPrefab == null)
        {
            Debug.LogError($"[LobbyManager] {classLabel} prefab is not assigned in the Inspector!");
            return;
        }

        selectedPrefabName = targetPrefab.name;

        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning($"[LobbyManager] Selected {classLabel} ({selectedPrefabName}) before joining a room; will apply on room join.");
            return;
        }

        SetAssignedPrefabProperty(selectedPrefabName);
    }

    private void SetAssignedPrefabProperty(string prefabName)
    {
        Hashtable customProps = new Hashtable
        {
            { "AssignedPrefab", prefabName }
        };

        PhotonNetwork.LocalPlayer.SetCustomProperties(customProps);
        Debug.Log($"[Lobby] Local Actor {PhotonNetwork.LocalPlayer.ActorNumber} assigned prefab: {prefabName}");
    }

    public void StartGame(string gameSceneName)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.LoadLevel(gameSceneName);
        }
    }
}