using System.Collections;
using Photon.Pun;
using UnityEngine;

namespace DungeonGame
{
    public class PlayerDeathPanelUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject deathPanel;

        private DungeonPlayer _boundPlayer;
        private Coroutine _findPlayerRoutine;

        private void OnEnable()
        {
            SetPanelActive(false);
            _findPlayerRoutine = StartCoroutine(BindLocalPlayerRoutine());
        }

        private void OnDisable()
        {
            if (_findPlayerRoutine != null)
            {
                StopCoroutine(_findPlayerRoutine);
                _findPlayerRoutine = null;
            }

            UnbindPlayer();
            SetPanelActive(false);
        }

        private IEnumerator BindLocalPlayerRoutine()
        {
            while (_boundPlayer == null)
            {
                DungeonPlayer localPlayer = FindLocalDungeonPlayer();
                if (localPlayer != null)
                {
                    BindPlayer(localPlayer);
                    yield break;
                }

                yield return new WaitForSeconds(0.2f);
            }
        }

        private DungeonPlayer FindLocalDungeonPlayer()
        {
            DungeonPlayer[] players = FindObjectsByType<DungeonPlayer>(FindObjectsSortMode.None);

            foreach (DungeonPlayer player in players)
            {
                if (player == null)
                    continue;

                if (!PhotonNetwork.InRoom)
                    return player;

                if (player.photonView != null && player.photonView.IsMine)
                    return player;
            }

            return null;
        }

        private void BindPlayer(DungeonPlayer player)
        {
            if (_boundPlayer == player)
                return;

            UnbindPlayer();
            _boundPlayer = player;

            _boundPlayer.PlayerDied += HandlePlayerDied;
            _boundPlayer.PlayerRevived += HandlePlayerRevived;

            // Sync immediately in case the player is already dead when binding.
            SetPanelActive(_boundPlayer.IsDead);
        }

        private void UnbindPlayer()
        {
            if (_boundPlayer == null)
                return;

            _boundPlayer.PlayerDied -= HandlePlayerDied;
            _boundPlayer.PlayerRevived -= HandlePlayerRevived;
            _boundPlayer = null;
        }

        private void HandlePlayerDied(DungeonPlayer player)
        {
            SetPanelActive(true);
        }

        private void HandlePlayerRevived(DungeonPlayer player)
        {
            SetPanelActive(false);
        }

        private void SetPanelActive(bool active)
        {
            if (deathPanel != null && deathPanel.activeSelf != active)
            {
                deathPanel.SetActive(active);
            }
        }
    }
}