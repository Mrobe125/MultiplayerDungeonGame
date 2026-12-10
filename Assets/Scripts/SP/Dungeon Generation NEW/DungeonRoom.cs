
using UnityEngine;
using DungeonGame;
using Photon.Pun;

public enum DungeonRoomType
{
    Start,
    Normal,
    End
}

public class DungeonRoom : MonoBehaviour
{
    [Header("Room Settings")]
    public DungeonRoomType roomType = DungeonRoomType.Normal;
    public Vector2Int gridSize = Vector2Int.one;

    [Header("Door Connections")]
    public DungeonDoor[] doors;

    [Header("Overlap Detection")]
    public BoxCollider footprint;

    [Header("Room Contents")]
    public Transform enemySpawnPoint;
    public Transform[] patrolPoints;
    public GameObject[] enemyTypes;
    public int maxEnemySpawn;

    // =====================================================
    // ENEMY SPAWNING
    // =====================================================

    public void SpawnEnemiesInRoom()
    {
        // Only the Master Client should spawn network enemies.
        if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
            return;

        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogWarning(
                $"[{name}] No enemy prefabs assigned.",
                this
            );
            return;
        }

        if (enemySpawnPoint == null)
        {
            Debug.LogWarning(
                $"[{name}] Enemy Spawn Point is not assigned.",
                this
            );
            return;
        }

        if (maxEnemySpawn <= 0)
            return;

        int enemiesToSpawn =
            Random.Range(0, maxEnemySpawn + 1);

        if (enemiesToSpawn == 0)
            return;

        for (int i = 0; i < enemiesToSpawn; i++)
        {
            GameObject enemyPrefab =
                enemyTypes[Random.Range(0, enemyTypes.Length)];

            if (enemyPrefab == null)
                continue;

            Vector3 spawnPosition =
                enemySpawnPoint.position;

            Quaternion spawnRotation =
                enemySpawnPoint.rotation;

            GameObject newEnemy;

            if (PhotonNetwork.InRoom)
            {
                // Network spawn: every player receives this enemy.
                // The Master Client owns the spawned enemy.
                newEnemy = PhotonNetwork.Instantiate(
                    enemyPrefab.name,
                    spawnPosition,
                    spawnRotation
                );
            }
            else
            {
                // Normal offline spawning.
                newEnemy = Instantiate(
                    enemyPrefab,
                    spawnPosition,
                    spawnRotation
                );
            }

            if (newEnemy == null)
                continue;

            // Assign patrol points before EnemyBase.Start runs.
            EnemyBase enemyBase =
                newEnemy.GetComponent<EnemyBase>();

            if (enemyBase != null)
            {
                enemyBase.patrolPoints = patrolPoints;
            }
            else
            {
                Debug.LogWarning(
                    $"{enemyPrefab.name} does not have EnemyBase.",
                    newEnemy
                );
            }

            Debug.Log(
                $"[{name}] Spawned {enemyPrefab.name} " +
                $"({i + 1}/{enemiesToSpawn}).",
                newEnemy
            );
        }
    }

    // =====================================================
    // DOOR CONNECTIONS
    // =====================================================

    public void ResetDoors()
    {
        foreach (DungeonDoor door in doors)
        {
            if (door != null)
                door.Disconnect();
        }
    }

    public DungeonDoor GetRandomAvailableDoor()
    {
        int availableCount = 0;

        foreach (DungeonDoor door in doors)
        {
            if (door != null && !door.IsConnected)
                availableCount++;
        }

        if (availableCount == 0)
            return null;

        int chosen = Random.Range(0, availableCount);

        foreach (DungeonDoor door in doors)
        {
            if (door == null || door.IsConnected)
                continue;

            if (chosen == 0)
                return door;

            chosen--;
        }

        return null;
    }

    // =====================================================
    // GIZMOS
    // =====================================================

    private void OnDrawGizmosSelected()
    {
        if (footprint == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.matrix =
            footprint.transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            footprint.center,
            footprint.size
        );
    }
}
