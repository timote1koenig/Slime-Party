using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class ZombieWinManager : MonoBehaviour
{
    public static ZombieWinManager Instance { get; private set; }
    private int numberOfPlayers = 0;
    private static List<int> Scores = new() { 50, 25, 10, 5 };
    public List<int> PlayersLeaderboard = new List<int>();
    public List<int> ScoreGiver = new List<int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        numberOfPlayers = PlayerManager.Instance.getPlayerCount();
        Debug.Log($"Number of players: {numberOfPlayers}, Scores: {string.Join(", ", Scores)}");
    }

    public void RegisterPlayerDeath(int id)
    {
        PlayersLeaderboard.Add(id);
        numberOfPlayers--;
        Debug.Log($"Player {id} has died. Remaining players: {numberOfPlayers}");
    }

    void Update()
    {
        if (numberOfPlayers == 1)
        {
            // find which player is still alive and add them to the leaderboard
            foreach (var player in PlayerManager.Instance.Players)
            {
                if (!PlayersLeaderboard.Contains((int)player.Key))
                {
                    PlayersLeaderboard.Add((int)player.Key);
                    Debug.Log($"Player {player.Key} is the last player standing and is number 1.");
                    break;
                }
            }
            for (int i = 0; i < PlayersLeaderboard.Count; i++)
            {
                Debug.Log($"Player {PlayersLeaderboard[i]} is number {PlayerManager.Instance.getPlayerCount() - i}.");
                ScoreGiver.Add(Scores[PlayerManager.Instance.getPlayerCount() - i - 1]);
            }
            if (ScoreGiver.Count < 4)
            {
                for (int i = ScoreGiver.Count; i < 4; i++)
                {
                    ScoreGiver.Add(0);
                }
            }
            numberOfPlayers = 0;
            PlayerManager.
                Instance.WinLauncher(ScoreGiver[0], ScoreGiver[1], ScoreGiver[2], ScoreGiver[3]);
        }
    }
}
