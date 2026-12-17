using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class DeathArea : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        NetworkObject target = other.GetComponentInParent<NetworkObject>();


        if (target != null && target.CompareTag("Player"))
        {
            Debug.Log("Player Fell off the map!");
            SnowBallWinManager.Instance.RegisterPlayerDeath((int)target.OwnerClientId);
            target.Despawn(true);
            return;
        }
    }
}
