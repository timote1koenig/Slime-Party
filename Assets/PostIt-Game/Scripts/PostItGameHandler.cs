using System;
using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;

/// <summary>A post-it lying on the desk, waiting to be picked up.</summary>
public struct GroundPostIt : INetworkSerializable, IEquatable<GroundPostIt>
{
    public int Id;
    public Vector3 Position;
    public byte Code;
    public double SpawnTime;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Id);
        serializer.SerializeValue(ref Position);
        serializer.SerializeValue(ref Code);
        serializer.SerializeValue(ref SpawnTime);
    }

    public bool Equals(GroundPostIt other) =>
        Id == other.Id && Code == other.Code && Position == other.Position && SpawnTime.Equals(other.SpawnTime);
}

/// <summary>
/// Rules of the post-it game (server authoritative).
/// Shake (Q/E) to drop post-its, walk over dropped post-its to carry them,
/// bump into another slime to stick one on it. Fewest post-its at the end wins.
/// </summary>
public class PostItGameHandler : NetworkBehaviour, IMiniGameHandler
{
    public enum Phase : byte { Waiting, Countdown, Playing, Finished }

    public static PostItGameHandler Instance { get; private set; }

    [Header("Round")]
    [Tooltip("Extra time before the countdown so every player is spawned.")]
    [SerializeField] private float spawnGraceTime = 1.5f;
    [SerializeField] private float countdownTime = 3f;
    [SerializeField] private float roundTime = 60f;
    [SerializeField] private float resultsTime = 5f;

    [Header("Post-its")]
    [SerializeField] private int startingPostIts = 12;
    [SerializeField] private int shakesPerPostIt = 5;
    [SerializeField] private float minShakeInterval = 0.05f;
    [SerializeField] private int maxCarry = 3;

    [Header("Ground post-its")]
    [SerializeField] private float groundLifetime = 8f;
    [SerializeField] private int maxGroundPostIts = 40;
    [SerializeField] private Vector2 dropDistance = new(0.9f, 1.8f);
    [SerializeField] private float groundNoteSize = 0.45f;
    [SerializeField] private Transform groundVisualRoot;

    [Header("Contact")]
    [SerializeField] private float pickupRadius = 0.9f;
    [SerializeField] private float stickRadius = 1.15f;
    [SerializeField] private float invulnerableTime = 1.5f;
    [SerializeField] private float stickCooldown = 0.35f;

    [Header("Arena (desk area players can walk on)")]
    [SerializeField] private Vector2 arenaHalfSize = new(12f, 8f);
    [SerializeField] private float walkableMaxHeight = 0.35f;

    [Header("Score given to 1st, 2nd, 3rd, 4th")]
    [SerializeField] private int[] rankScores = { 50, 25, 10, 5 };

    private readonly NetworkVariable<Phase> phase = new(Phase.Waiting);
    private readonly NetworkVariable<double> phaseEndTime = new();
    private readonly NetworkList<GroundPostIt> ground = new();

    private readonly Dictionary<int, GameObject> groundVisuals = new();
    private readonly Dictionary<int, float> groundAppearTime = new();
    private readonly List<int> idBuffer = new();

    private int nextGroundId = 1;
    private readonly int[] finalScores = new int[4];
    private bool scoresSent;

    // ---------- Public read-only info (HUD, PostItBody) ----------
    public Phase CurrentPhase => phase.Value;
    public bool IsPlaying => IsSpawned && phase.Value == Phase.Playing;
    public float TimeLeft => IsSpawned ? Mathf.Max(0f, (float)(phaseEndTime.Value - Now)) : 0f;
    public float CountdownTime => countdownTime;
    public float RoundTime => roundTime;
    public int StartingPostIts => startingPostIts;
    public int ShakesPerPostIt => Mathf.Max(1, shakesPerPostIt);
    public float MinShakeInterval => minShakeInterval;
    public int MaxCarry => maxCarry;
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

    public override void OnNetworkSpawn()
    {
        ground.OnListChanged += OnGroundChanged;
        SyncGroundVisuals();
    }

    public override void OnNetworkDespawn()
    {
        ground.OnListChanged -= OnGroundChanged;
    }

    /// <summary>Called by MiniGameManager (once per spawned player, so it must be idempotent).</summary>
    public void StartMiniGame()
    {
        if (!IsServer || phase.Value != Phase.Waiting) return;

        SetPhase(Phase.Countdown, spawnGraceTime + countdownTime);
        Debug.Log("[POST-IT] Countdown started.");
    }

    private void Update()
    {
        if (!IsSpawned) return;

        AnimateGroundVisuals();

        if (IsServer)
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
                ExpireGround(now);
                HandlePickups();
                HandleSticks(now);
                if (now >= phaseEndTime.Value)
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

    private void ExpireGround(double now)
    {
        for (int i = ground.Count - 1; i >= 0; i--)
            if (now - ground[i].SpawnTime > groundLifetime)
                ground.RemoveAt(i);
    }

    private void HandlePickups()
    {
        foreach (PostItBody body in PostItBody.All)
        {
            if (!body.IsSpawned) continue;

            for (int i = ground.Count - 1; i >= 0 && body.Carried < maxCarry; i--)
            {
                if (FlatDistance(body.transform.position, ground[i].Position) > pickupRadius) continue;

                ground.RemoveAt(i);
                body.ServerAddCarried(1);
            }
        }
    }

    private void HandleSticks(double now)
    {
        foreach (PostItBody attacker in PostItBody.All)
        {
            if (!attacker.IsSpawned || attacker.Carried <= 0 || now < attacker.NextStickTime) continue;

            foreach (PostItBody victim in PostItBody.All)
            {
                if (victim == attacker || !victim.IsSpawned || now < victim.InvulnerableUntil) continue;

                Vector3 a = attacker.transform.position;
                Vector3 v = victim.transform.position;
                if (FlatDistance(a, v) > stickRadius || Mathf.Abs(a.y - v.y) > 1.2f) continue;

                if (!victim.ServerTryAddNote(PostItVisuals.PlayerCode(attacker.PlayerIndex))) continue;

                attacker.ServerAddCarried(-1);
                attacker.NextStickTime = now + stickCooldown;
                victim.InvulnerableUntil = now + invulnerableTime;

                float side = Vector3.Dot(v - a, victim.transform.right);
                victim.SlapFxRpc((sbyte)(side >= 0f ? 1 : -1));
                break;
            }
        }
    }

    public void ServerSpawnGround(Vector3 from, byte code)
    {
        if (!IsServer) return;

        if (ground.Count >= maxGroundPostIts)
            ground.RemoveAt(0);

        ground.Add(new GroundPostIt
        {
            Id = nextGroundId++,
            Position = FindDropPosition(from),
            Code = code,
            SpawnTime = Now
        });
    }

    private Vector3 FindDropPosition(Vector3 from)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float distance = UnityEngine.Random.Range(dropDistance.x, dropDistance.y);
            Vector3 point = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            point = ClampToArena(point);

            // Only drop on the desk surface, not on top of a mug or a keyboard.
            if (Physics.Raycast(point + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 12f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.point.y <= walkableMaxHeight)
            {
                return hit.point + Vector3.up * 0.01f;
            }
        }

        Vector3 fallback = ClampToArena(from);
        fallback.y = 0.01f;
        return fallback;
    }

    private Vector3 ClampToArena(Vector3 point)
    {
        point.x = Mathf.Clamp(point.x, -arenaHalfSize.x, arenaHalfSize.x);
        point.z = Mathf.Clamp(point.z, -arenaHalfSize.y, arenaHalfSize.y);
        return point;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // ------------------------------------------------------------------
    // End of round
    // ------------------------------------------------------------------

    private void FinishRound()
    {
        var bodies = new List<PostItBody>();
        foreach (PostItBody body in PostItBody.All)
            if (body.IsSpawned) bodies.Add(body);

        bodies.Sort((x, y) =>
        {
            int byCount = x.NoteCount.CompareTo(y.NoteCount);
            return byCount != 0 ? byCount : x.PlayerIndex.CompareTo(y.PlayerIndex);
        });

        Array.Clear(finalScores, 0, finalScores.Length);
        var text = new StringBuilder("<size=120%>RESULTS</size>\n");

        foreach (PostItBody body in bodies)
        {
            // Ties share the same rank.
            int rank = 1;
            foreach (PostItBody other in bodies)
                if (other.NoteCount < body.NoteCount) rank++;

            int score = rankScores.Length == 0 ? 0 : rankScores[Mathf.Min(rank - 1, rankScores.Length - 1)];

            // Same convention as the zombie game: score index = client id.
            if (body.OwnerClientId < (ulong)finalScores.Length)
                finalScores[body.OwnerClientId] += score;

            string hex = PostItVisuals.Hex(PostItVisuals.PlayerColor(body.PlayerIndex));
            text.AppendLine($"{rank}. <color=#{hex}>P{body.PlayerIndex + 1}</color>   {body.NoteCount} post-its   +{score}");
        }

        ResultsRpc(text.ToString());
        SetPhase(Phase.Finished, resultsTime);
        Debug.Log("[POST-IT] Round finished.\n" + text);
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
            Debug.LogWarning("[POST-IT] No PlayerManager (scene started without the lobby?). Scores not sent.");
            return;
        }

        PlayerManager.Instance.WinLauncher(finalScores[0], finalScores[1], finalScores[2], finalScores[3]);
    }

    // ------------------------------------------------------------------
    // Ground post-it visuals (everyone)
    // ------------------------------------------------------------------

    private void OnGroundChanged(NetworkListEvent<GroundPostIt> change) => SyncGroundVisuals();

    private void SyncGroundVisuals()
    {
        Transform parent = groundVisualRoot != null ? groundVisualRoot : transform;

        // Remove visuals that are not in the list anymore.
        idBuffer.Clear();
        foreach (int id in groundVisuals.Keys)
        {
            bool stillThere = false;
            for (int i = 0; i < ground.Count; i++)
                if (ground[i].Id == id) { stillThere = true; break; }
            if (!stillThere) idBuffer.Add(id);
        }

        foreach (int id in idBuffer)
        {
            if (groundVisuals[id] != null) Destroy(groundVisuals[id]);
            groundVisuals.Remove(id);
            groundAppearTime.Remove(id);
        }

        // Add the new ones.
        for (int i = 0; i < ground.Count; i++)
        {
            GroundPostIt item = ground[i];
            if (groundVisuals.ContainsKey(item.Id)) continue;

            GameObject note = PostItVisuals.CreateNote($"Ground_{item.Id}", parent, groundNoteSize, item.Code);
            note.transform.SetPositionAndRotation(
                item.Position + Vector3.up * (0.005f + (item.Id % 20) * 0.0007f),
                Quaternion.Euler(90f, (item.Id * 47) % 360, 0f));   // lying flat, random angle

            groundVisuals[item.Id] = note;
            groundAppearTime[item.Id] = Time.time;
        }
    }

    private void AnimateGroundVisuals()
    {
        double now = Now;

        for (int i = 0; i < ground.Count; i++)
        {
            GroundPostIt item = ground[i];
            if (!groundVisuals.TryGetValue(item.Id, out GameObject note) || note == null) continue;

            // Falling in from body height.
            float t = Mathf.Clamp01((Time.time - groundAppearTime[item.Id]) / 0.3f);
            float y = Mathf.Lerp(1f, 0f, 1f - (1f - t) * (1f - t));
            Vector3 target = item.Position + Vector3.up * (0.005f + (item.Id % 20) * 0.0007f);
            note.transform.position = target + Vector3.up * y;

            // Blink before disappearing.
            float remaining = groundLifetime - (float)(now - item.SpawnTime);
            note.GetComponent<MeshRenderer>().enabled = remaining > 2f || Mathf.Repeat(Time.time * 6f, 1f) > 0.35f;
        }
    }
}
