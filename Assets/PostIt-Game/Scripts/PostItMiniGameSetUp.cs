using UnityEngine;

/// <summary>
/// The desk map is built in the editor, so there is nothing to generate at runtime:
/// we only give the 4 spawn points to the MiniGameManager.
/// </summary>
public class PostItMiniGameSetUp : MonoBehaviour, IMiniGameSetup
{
    [SerializeField] private Transform[] spawnPoints = new Transform[4];

    public bool IsReady { get; private set; }

    public Transform[] SpawnPoints => spawnPoints;

    public void Setup(int seed)
    {
        IsReady = true;
    }
}
