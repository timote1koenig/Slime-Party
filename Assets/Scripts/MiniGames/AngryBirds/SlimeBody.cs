using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Per-player part of AngrySlime (same role as PostItBody).
/// Lives on the slime character prefab that MiniGameManager spawns for each client.
///
/// The OWNER plays locally (shooting, physics, blocks, score) and publishes
/// Score / Result / FinishTime. The handler (server) only reads those values.
/// This replaces the old GameManager (local rules) and NetPlayerState (published values).
/// </summary>
[RequireComponent(typeof(SlimeSlingshot))]
public class SlimeBody : NetworkBehaviour
{
    public static readonly List<SlimeBody> All = new();
    public static SlimeBody Local { get; private set; }

    [Header("Clear rule")]
    [Range(0f, 1f)] public float clearRatio = 0.7f;

    [Header("Score")]
    public int bonusPerSlime = 500;
    public int maxTimeBonus = 1000;
    public float timeBonusLimit = 60f;

    // Owner writes, everybody reads.
    public readonly NetworkVariable<int> Score = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>0 = still playing / time up, 1 = clear, 2 = out of slimes.</summary>
    public readonly NetworkVariable<byte> Result = new((byte)0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public readonly NetworkVariable<float> FinishTime = new(float.MaxValue,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public int PlayerIndex => (int)(OwnerClientId % 4);

    // ---------- Local info for the HUD ----------
    public string LocalMessage { get; private set; } = "";
    public float Elapsed => elapsed;
    public int ShotsLeft => slingshot != null ? slingshot.ShotsLeft : 0;

    private SlimeSlingshot slingshot;
    private KnockableBlock[] blocks = new KnockableBlock[0];
    private float elapsed;
    private bool started;
    private bool locked;   // my game is over (clear, fail, or time up)

    private void Awake()
    {
        slingshot = GetComponent<SlimeSlingshot>();
    }

    public override void OnNetworkSpawn()
    {
        All.Add(this);

        if (!IsOwner)
        {
            // Other players' slimes are only a visual copy (position comes from NetworkTransform).
            slingshot.enabled = false;
            var otherTrajectory = GetComponent<SlimeTrajectory>();
            if (otherTrajectory != null) otherTrajectory.enabled = false;
            return;
        }

        Local = this;
        slingshot.CanShoot = false;   // locked until the handler says Playing

        if (AngrySlimeMiniGameSetUp.Instance != null)
            blocks = AngrySlimeMiniGameSetUp.Instance.GetCastleBlocks(transform.position);

        var cam = FindFirstObjectByType<SlimeFollowCamera>();
        if (cam != null) cam.SetTarget(slingshot);
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        if (Local == this) Local = null;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner || locked) return;

        var handler = AngrySlimeGameHandler.Instance;
        if (handler == null) return;

        // Wait for the handler's countdown.
        if (!started)
        {
            if (handler.CurrentPhase == AngrySlimeGameHandler.Phase.Playing)
            {
                started = true;
                slingshot.CanShoot = true;
            }
            return;
        }

        // Round time is over: lock, score stays as it is.
        if (handler.CurrentPhase != AngrySlimeGameHandler.Phase.Playing)
        {
            locked = true;
            slingshot.CanShoot = false;
            LocalMessage = "TIME UP!";
            return;
        }

        elapsed += Time.deltaTime;

        int knocked = 0;
        int blockScore = 0;
        foreach (var b in blocks)
        {
            if (b == null || !b.IsKnocked) continue;
            knocked++;
            blockScore += b.points;
        }

        if (Score.Value != blockScore) Score.Value = blockScore;

        if (blocks.Length > 0 && knocked >= Mathf.CeilToInt(blocks.Length * clearRatio))
        {
            OnClear(blockScore);
            return;
        }

        if (slingshot.CurrentState == SlimeSlingshot.State.Done)
            OnFail(blockScore);
    }

    private void OnClear(int blockScore)
    {
        locked = true;
        slingshot.CanShoot = false;

        int slimeBonus = slingshot.ShotsLeft * bonusPerSlime;
        int timeBonus = Mathf.RoundToInt(maxTimeBonus * Mathf.Clamp01(1f - elapsed / timeBonusLimit));
        int total = blockScore + slimeBonus + timeBonus;

        Score.Value = total;
        FinishTime.Value = elapsed;
        Result.Value = 1;

        LocalMessage =
            $"CLEAR!\n<size=35%>Blocks {blockScore} + Slimes {slimeBonus} + Time {timeBonus}\n" +
            $"Score {total}\nWaiting for others...</size>";
    }

    private void OnFail(int blockScore)
    {
        locked = true;

        Score.Value = blockScore;
        FinishTime.Value = elapsed;
        Result.Value = 2;

        LocalMessage = $"FINISH!\n<size=35%>Score {blockScore}\nWaiting for others...</size>";
    }
}