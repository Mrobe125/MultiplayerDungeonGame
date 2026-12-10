
using System.Collections;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class GameSpawner : MonoBehaviourPunCallbacks
{
    [Header("Spawn Locations")]
    [Tooltip("Element 0 = Actor 1, Element 1 = Actor 2")]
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
        if (targetPlayer.ActorNumber == PhotonNetwork.LocalPlayer.ActorNumber &&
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
        float timeout = 30f;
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
                $"[GameSpawner] Failed to spawn Actor " +
                $"{PhotonNetwork.LocalPlayer.ActorNumber}. " +
                "Check room connection and class selection."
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

        Player localPlayer = PhotonNetwork.LocalPlayer;

        // Make sure this player has selected a prefab.
        if (!localPlayer.CustomProperties.TryGetValue(
                SelectedPrefabKey, out object prefabValue))
            return;

        string prefabName = prefabValue as string;

        if (string.IsNullOrEmpty(prefabName))
        {
            Debug.LogError(
                "[GameSpawner] Selected prefab name is empty."
            );
            return;
        }

        // Prevent duplicate spawning if another GameSpawner
        // instance has already spawned this actor's character.
        if (LocalPlayerAlreadyExists(localPlayer.ActorNumber))
        {
            hasSpawned = true;

            Debug.Log(
                $"[GameSpawner] Actor {localPlayer.ActorNumber} " +
                "already has a player. Skipping spawn."
            );

            return;
        }

        // Verify prefab exists in Resources.
        GameObject prefabCheck =
            Resources.Load<GameObject>(prefabName);

        if (prefabCheck == null)
        {
            Debug.LogError(
                $"[GameSpawner] Could not find '{prefabName}' " +
                "inside a Resources folder."
            );
            return;
        }

        // Determine spawn location using Actor Number.
        Vector3 spawnPosition = Vector3.zero;
        Quaternion spawnRotation = Quaternion.identity;

        int actorNumber = localPlayer.ActorNumber;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            int spawnIndex = (actorNumber - 1) % spawnPoints.Length;

            if (spawnPoints[spawnIndex] != null)
            {
                spawnPosition = spawnPoints[spawnIndex].position;
                spawnRotation = spawnPoints[spawnIndex].rotation;
            }
            else
            {
                Debug.LogWarning(
                    $"[GameSpawner] Spawn point {spawnIndex} is empty."
                );
            }
        }
        else
        {
            Debug.LogWarning(
                "[GameSpawner] No spawn points assigned. " +
                "Spawning at world origin."
            );
        }

        // Each client spawns its own selected character.
        GameObject playerObject = PhotonNetwork.Instantiate(
            prefabName,
            spawnPosition,
            spawnRotation
        );

        if (playerObject == null)
        {
            Debug.LogError(
                "[GameSpawner] Photon failed to instantiate player."
            );
            return;
        }

        hasSpawned = true;

        PhotonView playerView =
            playerObject.GetComponent<PhotonView>();

        if (playerView != null)
        {
            Debug.Log(
                $"[GameSpawner] SPAWNED SUCCESSFULLY\n" +
                $"Prefab: {prefabName}\n" +
                $"Actor: {actorNumber}\n" +
                $"View ID: {playerView.ViewID}\n" +
                $"Owner Actor: {playerView.OwnerActorNr}\n" +
                $"IsMine: {playerView.IsMine}"
            );
        }
        else
        {
            Debug.LogError(
                "[GameSpawner] Spawned prefab has no root PhotonView."
            );
        }
    }

    private bool LocalPlayerAlreadyExists(int actorNumber)
    {
        PhotonView[] existingViews = FindObjectsOfType<PhotonView>();

        foreach (PhotonView view in existingViews)
        {
            if (view == null)
                continue;

            if (view.OwnerActorNr != actorNumber)
                continue;

            // Both Warrior and Wizard should have PlayerMovement.
            PlayerMovement movement =
                view.GetComponent<PlayerMovement>();

            if (movement == null)
                movement = view.GetComponentInChildren<PlayerMovement>(true);

            if (movement != null)
                return true;
        }

        return false;
    }
}
