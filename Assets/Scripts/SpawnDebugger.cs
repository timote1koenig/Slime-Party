
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SpawnDebugger : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        Debug.Log(
            $"[DEBUG SPAWN] OnNetworkSpawn | " +
            $"LocalClientId: {NetworkManager.LocalClientId} | " +
            $"OwnerClientId: {OwnerClientId} | " +
            $"IsServer: {IsServer} | " +
            $"IsOwner: {IsOwner} | " +
            $"Position: {transform.position}"
        );

        StartCoroutine(CheckPosition());
    }

    private IEnumerator CheckPosition()
    {
        yield return null;
        LogPosition("1 FRAME");

        yield return new WaitForSeconds(1f);
        LogPosition("1 SECOND");

        yield return new WaitForSeconds(2f);
        LogPosition("3 SECONDS");
    }

    private void LogPosition(string moment)
    {
        Debug.Log(
            $"[DEBUG POSITION {moment}] | " +
            $"LocalClientId: {NetworkManager.LocalClientId} | " +
            $"OwnerClientId: {OwnerClientId} | " +
            $"IsOwner: {IsOwner} | " +
            $"NetworkObjectId: {NetworkObjectId} | " +
            $"Position: {transform.position}"
        );
    }
}
