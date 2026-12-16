using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class DeathArea : MonoBehaviour
{
    // Prevents multiple colliders on the same player from triggering death twice
    private readonly HashSet<ulong> _processedNetworkObjects = new HashSet<ulong>();

    private void OnTriggerEnter(Collider other)
    {
        // Only the server/host should authoritatively handle deaths and despawning
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        NetworkObject target = other.GetComponentInParent<NetworkObject>();
        if (target == null || !target.IsSpawned || !target.CompareTag("Player"))
            return;

        if (!_processedNetworkObjects.Add(target.NetworkObjectId))
            return;

        Debug.Log("Player Fell off the map!");

        if (SnowBallWinManager.Instance != null)
        {
            SnowBallWinManager.Instance.RegisterPlayerDeath((int)target.OwnerClientId);
        }

        // Despawn on the server; destroy the GameObject if appropriate for your player flow
        target.Despawn(true);
    }
}