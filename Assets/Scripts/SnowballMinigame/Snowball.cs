using Unity.Netcode;
using UnityEngine;

public class Snowball : MonoBehaviour
{
    [Header("Snowball Settings")]
    [SerializeField] private float forwardSpeed = 20f;
    [SerializeField] private float upwardSpeed = 5f;

    private NetworkObject networkObject;
    private NetworkObject playerNetworkObject;

    private void Start()
    {
        networkObject = GetComponent<NetworkObject>();
        Rigidbody rb = GetComponent<Rigidbody>();

        rb.AddForce(transform.forward * forwardSpeed, ForceMode.Impulse);
        rb.AddForce(transform.up * upwardSpeed, ForceMode.Impulse);
        Destroy(gameObject, 5f);
    }

    private void OnTriggerEnter(Collider other)
    {
        switch
            (other.tag)
            {
                case "Player":
                Debug.Log("Player hit by snowball!");
                playerNetworkObject = other.GetComponent<NetworkObject>();
                    
                    if (playerNetworkObject != null && playerNetworkObject.IsOwner)
                    {
                        playerNetworkObject.Despawn();
                        Debug.Log("Player hit by snowball!");
                    }
                    break;
                case "Floor":
                    Debug.Log("Missed!");
                    break;
                default:
                    break;
            }
        if (networkObject != null && networkObject.IsOwner)
            networkObject.Despawn();
    }

}
