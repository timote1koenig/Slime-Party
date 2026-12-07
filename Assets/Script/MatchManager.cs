using System.Linq;
using System.Text;
using Unity.Netcode;
using UnityEngine;

public class MatchManager : NetworkBehaviour
{
    public GameManager gm;
    public int playersToStart = 2;
    public float countdown = 3f;

    NetworkVariable<double> startTime = new(-1);  // 시작 시각 (Host가 정함)
    bool ended;

    void Update()
    {
        if (!IsSpawned) return;

        if (!gm.IsStarted)
        {
            Countdown();
            return;
        }

        CheckResult();
    }

    void Countdown()
    {
        if (IsServer && startTime.Value < 0 &&
            NetworkManager.ConnectedClientsIds.Count >= playersToStart)
        {
            startTime.Value = NetworkManager.ServerTime.Time + countdown;
        }

        if (startTime.Value < 0) return;

        double remain = startTime.Value - NetworkManager.ServerTime.Time;
        if (remain > 0)
            gm.centerText.text = Mathf.CeilToInt((float)remain).ToString();
        else
            gm.StartGame();
    }

    // 모두 끝나면 점수로 순위 매기기
    void CheckResult()
    {
        if (ended || gm.ResultCode == 0) return;   // 나 아직 플레이 중

        var players = FindObjectsByType<NetPlayerState>(FindObjectsSortMode.None);
        foreach (var p in players)
            if (p.Result.Value == 0) return;       // 아직 누가 플레이 중

        // 점수 높은 순 → 같으면 빨리 끝낸 순 → 그래도 같으면 번호 순
        var ranking = players
            .OrderByDescending(p => p.Score.Value)
            .ThenBy(p => p.FinishTime.Value)
            .ThenBy(p => p.OwnerClientId)
            .ToList();

        int myRank = ranking.FindIndex(p => p.IsOwner) + 1;

        string title;
        if (myRank == 1) title = "YOU WIN!";
        else if (players.Length == 2) title = "YOU LOSE";
        else title = $"{Ordinal(myRank)} PLACE";

        var sb = new StringBuilder();
        for (int i = 0; i < ranking.Count; i++)
        {
            var p = ranking[i];
            string name = p.IsOwner ? "YOU" : $"P{p.OwnerClientId + 1}";
            sb.Append($"{i + 1}. {name}   {p.Score.Value}\n");
        }

        ended = true;
        gm.EndMatch($"{title}\n<size=35%>{sb}</size>");
    }

    string Ordinal(int n) => n == 2 ? "2ND" : n == 3 ? "3RD" : $"{n}TH";
}