using UnityEngine;

public interface IMiniGameSetup
{
    bool IsReady { get; }
    void Setup(int seed);
    Transform[] SpawnPoints { get; }
}
