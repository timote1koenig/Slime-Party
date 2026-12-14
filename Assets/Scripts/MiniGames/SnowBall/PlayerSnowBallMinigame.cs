using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;


[RequireComponent(typeof(CharacterController))]
public class SnowBallMinigame : NetworkBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionReference attackAction;

    [Header("Prefabs")]
    [SerializeField] private GameObject snowballPrefab;

    private CharacterController characterController;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Enable();
    }

    private void OnDisable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Disable();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;

        if (attackAction != null && attackAction.action != null && attackAction.action.WasPressedThisFrame())
            PerformAttackRpc();
    }

    [Rpc(SendTo.Server)]
    private void PerformAttackRpc()
    {
        if (snowballPrefab == null) return;

        Vector3 position = transform.position + transform.forward + Vector3.up;
        GameObject snowball = Instantiate(snowballPrefab, position, transform.rotation);
        snowball.GetComponent<NetworkObject>().Spawn(true);

        Debug.Log("Throw snowball");
    }
}