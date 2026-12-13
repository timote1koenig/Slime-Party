
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerManager : NetworkBehaviour
{
    public static PlayerManager Instance { get; private set; }

    private Dictionary<ulong, NetworkPlayer> players = new();

    public IReadOnlyDictionary<ulong, NetworkPlayer> Players => players;

    private NetworkVariable<int> ScorePlayer1 = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> ScorePlayer2 = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> ScorePlayer3 = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<int> ScorePlayer4 = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log("[PlayerManager] Network spawned.");
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this)
            Instance = null;
    }

    public void RegisterPlayer(NetworkPlayer player)
    {
        ulong clientId = player.OwnerClientId;

        if (players.ContainsKey(clientId))
            return;

        players.Add(clientId, player);

        Debug.Log($"PlayerManager : player {clientId} registered.");
    }

    public void UnregisterPlayer(ulong clientId)
    {
        if (!players.ContainsKey(clientId))
            return;

        players.Remove(clientId);

        Debug.Log($"PlayerManager : player {clientId} unregistered.");
    }

    public NetworkPlayer GetPlayer(ulong clientId)
    {
        players.TryGetValue(clientId, out NetworkPlayer player);
        return player;
    }

    public int getPlayerCount()
    {
        return players.Count;
    }

    public int GetScorePlayer1() => ScorePlayer1.Value;
    public int GetScorePlayer2() => ScorePlayer2.Value;
    public int GetScorePlayer3() => ScorePlayer3.Value;
    public int GetScorePlayer4() => ScorePlayer4.Value;

    public void WinLauncher(int scorePlayer1, int scorePlayer2, int scorePlayer3 = 0, int scorePlayer4 = 0)
    {
        if (!IsServer)
            return;

        ScorePlayer1.Value += scorePlayer1;
        ScorePlayer2.Value += scorePlayer2;
        ScorePlayer3.Value += scorePlayer3;
        ScorePlayer4.Value += scorePlayer4;
        NetworkManager.Singleton.SceneManager.LoadScene(
            "LeaderBoardScene",
            LoadSceneMode.Single
        );
    }
}
