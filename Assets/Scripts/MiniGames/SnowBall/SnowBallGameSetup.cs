using UnityEngine;
using System.Collections;

public class SnowBallMiniGameSetup : MonoBehaviour, IMiniGameSetup
{
    [SerializeField] private Transform[] playerSpawnTransforms = new Transform[4];

    public Transform[] SpawnPoints => playerSpawnTransforms;

    private bool ready = false;
    public bool IsReady => ready;

    private void Awake()
    {
        ready = true;
    }

    public void Setup(int seed)
    {
        return;
    }
}
