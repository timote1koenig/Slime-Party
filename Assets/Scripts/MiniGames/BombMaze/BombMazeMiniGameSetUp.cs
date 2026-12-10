using System.Collections;
using UnityEngine;

[RequireComponent(typeof(MazeBuilder))]
public class BombMazeMiniGameSetUp : MonoBehaviour, IMiniGameSetup
{
    private MazeBuilder mazeBuilder;

    private Transform[] playerSpawnTransforms = new Transform[4];

    public Transform[] SpawnPoints => playerSpawnTransforms;

    private bool ready = false;
    public bool IsReady => ready;

    private void Awake()
    {
        mazeBuilder = GetComponent<MazeBuilder>();
    }

    public void Setup(int seed)
    {
        playerSpawnTransforms = mazeBuilder.GenerateWithSeed(seed);
        StartCoroutine(WaitUntilReady());
    }

    private IEnumerator WaitUntilReady()
    {
        yield return new WaitUntil(() => mazeBuilder.IsReady);
        ready = true;
    }
}
