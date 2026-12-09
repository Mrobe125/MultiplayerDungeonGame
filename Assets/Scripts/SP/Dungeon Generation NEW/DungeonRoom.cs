using UnityEngine;
using DungeonGame;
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

    public void SpawnEnemiesInRoom()
    {
        int enemiesToSpawn = Random.Range(0, maxEnemySpawn + 1);

        if (enemiesToSpawn == 0) return;

        for (int i = 0; i < enemiesToSpawn; i++)
        {
            GameObject newEnemy = Instantiate(enemyTypes[Random.Range(0, enemyTypes.Length)], enemySpawnPoint.position, Quaternion.identity, null);
            newEnemy.GetComponent<EnemyBase>().patrolPoints = patrolPoints;
            newEnemy.transform.position = enemySpawnPoint.position;
        }
    }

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

    private void OnDrawGizmosSelected()
    {
        if (footprint == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.matrix = footprint.transform.localToWorldMatrix;

        Gizmos.DrawWireCube(
            footprint.center,
            footprint.size
        );
    }
}