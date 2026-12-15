using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Snowball : NetworkBehaviour
{
    [Header("Snowball Settings")]
    [SerializeField] private float forwardSpeed = 20f;
    [SerializeField] private float upwardSpeed = 5f;
    [SerializeField] private float lifetime = 5f;

    [HideInInspector] public ulong throwerId = ulong.MaxValue;

    private bool hasHit;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        Rigidbody rb = GetComponent<Rigidbody>();
        Vector3 impulse = transform.forward * forwardSpeed + transform.up * upwardSpeed;
        rb.AddForce(impulse, ForceMode.Impulse);

        Invoke(nameof(DespawnSnowball), lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !IsSpawned || hasHit)
            return;

        NetworkObject target = other.GetComponentInParent<NetworkObject>();

        if (target != null && target.CompareTag("Player"))
        {
            if (target.OwnerClientId == throwerId || !target.IsSpawned)
                return;

            hasHit = true;
            Debug.Log("Player hit by snowball!");
            SnowBallWinManager.Instance.RegisterPlayerDeath((int)target.OwnerClientId);
            target.Despawn(true);
            DespawnSnowball();
            return;
        }

        if (other.isTrigger || other.GetComponentInParent<Snowball>() != null)
            return;

        hasHit = true;
        DespawnSnowball();
    }

    private void DespawnSnowball()
    {
        if (IsServer && IsSpawned)
            NetworkObject.Despawn(true);
    }
}