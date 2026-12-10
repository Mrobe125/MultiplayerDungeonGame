using UnityEngine;
using Photon.Pun;
using ExitGames.Client.Photon;

public class NetworkDungeonManager : MonoBehaviourPunCallbacks
{
    [SerializeField] private DungeonGenerator dungeonGenerator;

    private const string SEED_KEY = "DungeonSeed";
    private int _lastAppliedSeed;
    private bool _hasGenerated;

    private void Start()
    {
        if (dungeonGenerator == null)
            dungeonGenerator = GetComponent<DungeonGenerator>();

        if (dungeonGenerator == null)
        {
            Debug.LogError("[NetworkDungeonManager] Missing DungeonGenerator reference.", this);
            return;
        }

        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            int offlineSeed = Random.Range(int.MinValue, int.MaxValue);
            ApplySeed(offlineSeed);
            return;
        }

        if (PhotonNetwork.IsMasterClient)
        {
            int seed = Random.Range(int.MinValue, int.MaxValue);

            Hashtable props = new Hashtable
            {
                { SEED_KEY, seed }
            };

            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
            ApplySeed(seed);
        }
        else if (PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(SEED_KEY, out object seedObj))
        {
            ApplySeed((int)seedObj);
        }
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (PhotonNetwork.IsMasterClient || dungeonGenerator == null)
            return;

        if (propertiesThatChanged.TryGetValue(SEED_KEY, out object seedObj))
        {
            ApplySeed((int)seedObj);
        }
    }

    private void ApplySeed(int seed)
    {
        if (_hasGenerated && _lastAppliedSeed == seed)
            return;

        _hasGenerated = true;
        _lastAppliedSeed = seed;
        dungeonGenerator.GenerateDungeon(seed);
    }
}