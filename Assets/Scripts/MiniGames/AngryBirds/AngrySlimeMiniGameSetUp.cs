using UnityEngine;

/// <summary>
/// The arena (4 castles + 4 slime spawn points) is built in the editor,
/// so nothing is generated at runtime. We only give the spawn points to the MiniGameManager
/// and tell each slime which castle is its own.
/// </summary>
public class AngrySlimeMiniGameSetUp : MonoBehaviour, IMiniGameSetup
{
    public static AngrySlimeMiniGameSetUp Instance { get; private set; }

    [Tooltip("One spawn point per player. Spawn point i is the slime of player i.")]
    [SerializeField] private Transform[] spawnPoints = new Transform[4];

    [Tooltip("castles[i] = root object of the castle that belongs to spawnPoints[i] (the CastleBuilder object).")]
    [SerializeField] private Transform[] castles = new Transform[4];

    public bool IsReady { get; private set; }

    public Transform[] SpawnPoints => spawnPoints;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Setup(int seed)
    {
        IsReady = true;
    }

    /// <summary>Blocks of the castle that belongs to the spawn point closest to this position.</summary>
    public KnockableBlock[] GetCastleBlocks(Vector3 slimePosition)
    {
        int best = -1;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null) continue;

            float d = (spawnPoints[i].position - slimePosition).sqrMagnitude;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }

        if (best < 0 || best >= castles.Length || castles[best] == null)
        {
            Debug.LogError("[ANGRY SLIME] No castle found for this slime. Check the castles array.");
            return new KnockableBlock[0];
        }

        return castles[best].GetComponentsInChildren<KnockableBlock>();
    }
}