using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class SnowBallMinigame : MonoBehaviour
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
        if (attackAction != null && attackAction.action != null && attackAction.action.WasPressedThisFrame())
            PerformAttack();
    }

    private void PerformAttack()
    {
        if (snowballPrefab != null)
        {
            GameObject snowball = Instantiate(snowballPrefab, transform.position + transform.forward + new Vector3(0, 1, 0), transform.rotation);
        }
        Debug.Log("Throw snowball");
    }
}