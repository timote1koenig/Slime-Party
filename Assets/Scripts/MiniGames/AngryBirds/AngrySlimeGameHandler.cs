using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Rules of the AngrySlime minigame (server authoritative for the match flow).
/// Each player shoots slimes at their own castle. The round ends when everybody
/// is finished or when the time is up. Highest score wins.
/// Replaces the old MatchManager (countdown, ranking) and the "start/end" part of GameManager.
/// </summary>
public class AngrySlimeGameHandler : NetworkBehaviour, IMiniGameHandler
{
    public enum Phase : byte { Waiting, Countdown, Playing, Finished }

    public static AngrySlimeGameHandler Instance { get; private set; }

    [Header("Round")]
    [Tooltip("Extra time before the countdown so every player is spawned.")]
    [SerializeField] private float spawnGraceTime = 1.5f;
    [SerializeField] private float countdownTime = 3f;
    [SerializeField] private float roundTime = 90f;
    [SerializeField] private float resultsTime = 5f;

    [Header("Score given to 1st, 2nd, 3rd, 4th")]
    [SerializeField] private int[] rankScores = { 50, 25, 10, 5 };

    private readonly NetworkVariable<Phase> phase = new(Phase.Waiting);
    private readonly NetworkVariable<double> phaseEndTime = new();

    private readonly int[] finalScores = new int[4];
    private bool scoresSent;

    // ---------- Public read-only info (HUD, SlimeBody) ----------
    public Phase CurrentPhase => phase.Value;
    public bool IsPlaying => IsSpawned && phase.Value == Phase.Playing;
    public float TimeLeft => IsSpawned ? Mathf.Max(0f, (float)(phaseEndTime.Value - Now)) : 0f;
    public float CountdownTime => countdownTime;
    public float RoundTime => roundTime;
    public string ResultsText { get; private set; } = "";

    private double Now => NetworkManager != null ? NetworkManager.ServerTime.Time : 0d;

    // ------------------------------------------------------------------

    private void Awake()
    {
        Instance = this;
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    /// <summary>Called by MiniGameManager (must be idempotent).</summary>
    public void StartMiniGame()
    {
        if (!IsServer || phase.Value != Phase.Waiting) return;

        SetPhase(Phase.Countdown, spawnGraceTime + countdownTime);
        Debug.Log("[ANGRY SLIME] Countdown started.");
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer) return;
        ServerTick();
    }

    // ------------------------------------------------------------------
    // Server game loop
    // ------------------------------------------------------------------

    private void ServerTick()
    {
        double now = Now;

        switch (phase.Value)
        {
            case Phase.Countdown:
                if (now >= phaseEndTime.Value)
                    SetPhase(Phase.Playing, roundTime);
                break;

            case Phase.Playing:
                if (now >= phaseEndTime.Value || AllPlayersFinished())
                    FinishRound();
                break;

            case Phase.Finished:
                if (!scoresSent && now >= phaseEndTime.Value)
                    SendScores();
                break;
        }
    }

    private void SetPhase(Phase newPhase, float duration)
    {
        phase.Value = newPhase;
        phaseEndTime.Value = Now + duration;
    }

    private bool AllPlayersFinished()
    {
        int count = 0;
        foreach (SlimeBody body in SlimeBody.All)
        {
            if (!body.IsSpawned) continue;
            count++;
            if (body.Result.Value == 0) return false;
        }
        return count > 0;
    }

    // ------------------------------------------------------------------
    // End of round
    // ------------------------------------------------------------------

    private static bool IsBetter(SlimeBody a, SlimeBody b)
    {
        if (a.Score.Value != b.Score.Value) return a.Score.Value > b.Score.Value;
        return a.FinishTime.Value < b.FinishTime.Value;   // same score: finished faster wins
    }

    private void FinishRound()
    {
        var bodies = new List<SlimeBody>();
        foreach (SlimeBody body in SlimeBody.All)
            if (body.IsSpawned) bodies.Add(body);

        bodies.Sort((x, y) =>
        {
            if (IsBetter(x, y)) return -1;
            if (IsBetter(y, x)) return 1;
            return x.PlayerIndex.CompareTo(y.PlayerIndex);
        });

        Array.Clear(finalScores, 0, finalScores.Length);
        var text = new StringBuilder("<size=120%>RESULTS</size>\n");

        foreach (SlimeBody body in bodies)
        {
            // Exact ties (same score and same time) share the rank.
            int rank = 1;
            foreach (SlimeBody other in bodies)
                if (IsBetter(other, body)) rank++;

            int score = rankScores.Length == 0 ? 0 : rankScores[Mathf.Min(rank - 1, rankScores.Length - 1)];

            // Same convention as the other minigames: score index = client id.
            if (body.OwnerClientId < (ulong)finalScores.Length)
                finalScores[body.OwnerClientId] += score;

            string state = body.Result.Value == 1 ? "CLEAR" : body.Result.Value == 2 ? "FINISH" : "TIME UP";
            text.AppendLine($"{rank}. P{body.PlayerIndex + 1}   {body.Score.Value}   {state}   +{score}");
        }

        ResultsRpc(text.ToString());
        SetPhase(Phase.Finished, resultsTime);
        Debug.Log("[ANGRY SLIME] Round finished.\n" + text);
    }

    [Rpc(SendTo.Everyone)]
    private void ResultsRpc(string text)
    {
        ResultsText = text;
    }

    private void SendScores()
    {
        scoresSent = true;

        if (PlayerManager.Instance == null)
        {
            Debug.LogWarning("[ANGRY SLIME] No PlayerManager (scene started without the lobby?). Scores not sent.");
            return;
        }

        PlayerManager.Instance.WinLauncher(finalScores[0], finalScores[1], finalScores[2], finalScores[3]);
    }
}