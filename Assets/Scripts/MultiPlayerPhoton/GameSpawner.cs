
using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class GameSpawner : MonoBehaviourPunCallbacks
{
    [Header("Spawn Locations")]
    [Tooltip("Element 0 = Player 1, Element 1 = Player 2")]
    [SerializeField] private Transform[] spawnPoints;

    private const string SelectedPrefabKey = "SelectedPrefab";

    private bool hasSpawned;
    private Coroutine spawnRoutine;

    private void Start()
    {
        BeginSpawnRetry();
    }

    public override void OnJoinedRoom()
    {
        BeginSpawnRetry();
    }

    public override void OnPlayerPropertiesUpdate(
        Player targetPlayer,
        Hashtable changedProps)
    {
        if (targetPlayer.IsLocal &&
            changedProps.ContainsKey(SelectedPrefabKey))
        {
            TrySpawnPlayer();
        }
    }

    private void BeginSpawnRetry()
    {
        if (hasSpawned || spawnRoutine != null)
            return;

        spawnRoutine = StartCoroutine(TrySpawnWithRetry());
    }

    private IEnumerator TrySpawnWithRetry()
    {
        float timeout = 15f;
        float timer = 0f;

        while (!hasSpawned && timer < timeout)
        {
            TrySpawnPlayer();

            if (hasSpawned)
                break;

            yield return new WaitForSeconds(0.2f);
            timer += 0.2f;
        }

        if (!hasSpawned)
        {
            Debug.LogError(
                "Could not spawn player. Check room connection and class selection."
            );
        }

        spawnRoutine = null;
    }

    private void TrySpawnPlayer()
    {
        if (hasSpawned)
            return;

        if (!PhotonNetwork.IsConnectedAndReady ||
            !PhotonNetwork.InRoom)
            return;

        if (!PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(
                SelectedPrefabKey, out object prefabValue))
            return;

        string prefabName = prefabValue as string;

        if (string.IsNullOrEmpty(prefabName))
        {
            Debug.LogError("Selected prefab name is empty.");
            return;
        }

        // Verify the selected prefab exists in Resources.
        GameObject prefabCheck = Resources.Load<GameObject>(prefabName);

        if (prefabCheck == null)
        {
            Debug.LogError(
                $"Could not find prefab '{prefabName}' in a Resources folder."
            );
            return;
        }

        Vector3 spawnPosition = Vector3.zero;
        Quaternion spawnRotation = Quaternion.identity;

        int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        int spawnIndex = actorNumber - 1;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            spawnIndex %= spawnPoints.Length;

            if (spawnPoints[spawnIndex] != null)
            {
                spawnPosition = spawnPoints[spawnIndex].position;
                spawnRotation = spawnPoints[spawnIndex].rotation;
            }
        }

        // This client spawns its own selected character.
        GameObject playerObject = PhotonNetwork.Instantiate(
            prefabName,
            spawnPosition,
            spawnRotation
        );

        if (playerObject == null)
        {
            Debug.LogError("Photon failed to instantiate the player.");
            return;
        }

        hasSpawned = true;

        Debug.Log(
            $"Spawned {prefabName} for Actor {actorNumber}. " +
            $"Local ownership: {playerObject.GetComponent<PhotonView>().IsMine}"
        );
    }
}
