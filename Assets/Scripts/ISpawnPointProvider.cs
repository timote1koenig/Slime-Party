using UnityEngine;

public interface ISpawnPointProvider
{
    bool IsReady { get; }
    Transform[] SpawnPoints { get; }
}
