
using UnityEngine;

namespace DungeonGame
{
    public class EnemyDeathDrop : MonoBehaviour
    {
        [Header("Drop Settings")]
        [SerializeField] private GameObject[] possibleDropPrefabs;
        [SerializeField, Range(0f, 1f)]
        private float dropChance = 0.5f;

        [Header("Drop Position")]
        [SerializeField] private Transform dropPoint;

        private bool hasDropped;

        public void DropItem()
        {
            if (hasDropped)
                return;

            hasDropped = true;

            if (possibleDropPrefabs == null ||
                possibleDropPrefabs.Length == 0)
                return;

            if (Random.value > dropChance)
                return;

            GameObject selectedPrefab =
                possibleDropPrefabs[
                    Random.Range(0, possibleDropPrefabs.Length)
                ];

            if (selectedPrefab == null)
                return;

            Vector3 spawnPosition = dropPoint != null
                ? dropPoint.position
                : transform.position;

            Instantiate(
                selectedPrefab,
                spawnPosition,
                Quaternion.identity
            );
        }
    }
}
