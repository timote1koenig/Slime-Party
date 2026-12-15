using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public enum CameraViewMode
{
    Original,
    ThirdPerson,
    FirstPerson
}

public class CameraViewSwitcher : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cam;
    [Tooltip("Used for first person (empty object at eye height, child of the player). Also the orbit pivot in third person.")]
    [SerializeField] private Transform headPoint;
    [Tooltip("Used for third person: only its distance from the head point is used as the orbit distance.")]
    [SerializeField] private Transform ThirdPersonPoint;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference lookAction;

    [Header("General")]
    [SerializeField] private CameraViewMode startMode = CameraViewMode.Original;
    [SerializeField] private float transitionTime = 0.35f;
    [SerializeField] private float lookSensitivity = 0.12f;
    [Tooltip("If on, the Original view follows the player. If off, the camera stays where it started.")]
    [SerializeField] private bool originalFollowsPlayer = false;

    [Header("Third Person")]
    [SerializeField] private Vector2 thirdPersonPitchLimits = new Vector2(-20f, 60f);

    [Header("First Person")]
    [SerializeField] private float firstPersonNearClip = 0.05f;
    [SerializeField] private Vector2 firstPersonPitchLimits = new Vector2(-80f, 80f);

    public CameraViewMode Mode => mode;
    public float Yaw => yaw;

    private CameraViewMode mode;
    private bool cameraBoundAtRuntime;
    private bool mazeCameraTransitionStarted;
    private PlayerMovement playerMovement;
    private Renderer[] playerRenderers;

    private Vector3 originalPosition;
    private Vector3 originalOffset;
    private Quaternion originalRotation;
    private float originalNearClip;
    private float thirdPersonDistance;

    private float yaw;
    private float pitch;

    private Vector3 fromPosition;
    private Quaternion fromRotation;
    private float blend = 1f;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerRenderers = GetComponentsInChildren<Renderer>(true);

        if (cam != null)
            originalNearClip = cam.nearClipPlane;
    }

    public override void OnNetworkSpawn()
    {
        TryStartMazeCameraTransition();
    }

    public override void OnGainedOwnership()
    {
        TryStartMazeCameraTransition();
    }

    public override void OnLostOwnership()
    {
        if (!mazeCameraTransitionStarted)
            return;

        if (cam != null)
        {
            cam.nearClipPlane = originalNearClip;
            cam = null;
        }

        if (playerMovement != null)
            playerMovement.enabled = true;

        SetPlayerRenderersEnabled(true);
        mode = CameraViewMode.Original;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        mazeCameraTransitionStarted = false;
    }

    private void TryStartMazeCameraTransition()
    {
        if (!IsOwner || mazeCameraTransitionStarted)
            return;

        MazeBuilder mazeBuilder = FindAnyObjectByType<MazeBuilder>();
        if (mazeBuilder == null || !mazeBuilder.TransitionToLocalPlayer)
            return;

        if (!mazeBuilder.HasCameraAnimator)
        {
            Debug.LogError("CameraViewSwitcher: MazeBuilder has no camera animator assigned.");
            return;
        }

        if (headPoint == null)
        {
            Debug.LogError("CameraViewSwitcher: No head point is assigned for the maze camera.");
            return;
        }

        if (Camera.main == null)
        {
            Debug.LogError("CameraViewSwitcher: Main Camera was not found in the maze scene.");
            return;
        }

        mazeCameraTransitionStarted = true;
        playerMovement = GetComponent<PlayerMovement>();
        if (playerMovement != null)
            playerMovement.enabled = false;

        SetPlayerRenderersEnabled(false);
        StartCoroutine(TransitionToMazePlayer(mazeBuilder, Camera.main));
    }

    private IEnumerator TransitionToMazePlayer(MazeBuilder mazeBuilder, Camera playerCamera)
    {
        while (IsSpawned && IsOwner && !mazeBuilder.IsReady)
            yield return null;

        if (!IsSpawned || !IsOwner)
            yield break;

        yield return mazeBuilder.GoToPlayerAnimation(headPoint);

        if (!IsSpawned || !IsOwner)
            yield break;

        BindCamera(playerCamera);
        SetMode(CameraViewMode.FirstPerson, instant: true);

        if (playerMovement != null)
            playerMovement.enabled = true;
    }

    private void SetPlayerRenderersEnabled(bool isEnabled)
    {
        foreach (Renderer playerRenderer in playerRenderers)
            playerRenderer.enabled = isEnabled;
    }

    private void OnEnable()
    {
        if (lookAction != null)
            lookAction.action.Enable();
    }

    private void OnDisable()
    {
        if (lookAction != null)
            lookAction.action.Disable();
    }

    private void Start()
    {
        if (cam == null || cameraBoundAtRuntime) return;

        CacheCameraState();
        SetMode(startMode, instant: true);
    }

    public void BindCamera(Camera camera)
    {
        if (camera == null)
        {
            Debug.LogError("CameraViewSwitcher: Cannot bind a null camera.");
            return;
        }

        cam = camera;
        cameraBoundAtRuntime = true;
        CacheCameraState();
    }

    private void CacheCameraState()
    {
        originalNearClip = cam.nearClipPlane;
        originalPosition = cam.transform.position;
        originalOffset = cam.transform.position - transform.position;
        originalRotation = cam.transform.rotation;

        if (ThirdPersonPoint != null && headPoint != null)
            thirdPersonDistance = Vector3.Distance(ThirdPersonPoint.position, headPoint.position);
    }

    private void Update()
    {
        if (mode == CameraViewMode.Original || lookAction == null || lookAction.action == null) return;

        Vector2 look = lookAction.action.ReadValue<Vector2>();
        yaw += look.x * lookSensitivity;
        pitch -= look.y * lookSensitivity;

        Vector2 limits = mode == CameraViewMode.FirstPerson
            ? firstPersonPitchLimits
            : thirdPersonPitchLimits;
        pitch = Mathf.Clamp(pitch, limits.x, limits.y);
    }

    private void LateUpdate()
    {
        GetDesiredPose(out Vector3 position, out Quaternion rotation);

        if (blend < 1f)
        {
            blend = transitionTime <= 0f ? 1f : Mathf.Min(1f, blend + Time.deltaTime / transitionTime);
            float t = Mathf.SmoothStep(0f, 1f, blend);
            position = Vector3.Lerp(fromPosition, position, t);
            rotation = Quaternion.Slerp(fromRotation, rotation, t);
        }

        if (cam == null) return;
        cam.transform.SetPositionAndRotation(position, rotation);
    }

    // ------------------------------------------------------------------

    public void SetMode(CameraViewMode newMode, bool instant)
    {
        if (cam == null)
        {
            Debug.LogError("CameraViewSwitcher: Bind a camera before changing view mode.");
            return;
        }

        mode = newMode;

        fromPosition = cam.transform.position;
        fromRotation = cam.transform.rotation;
        blend = instant ? 1f : 0f;

        if (mode != CameraViewMode.Original)
        {
            yaw = transform.eulerAngles.y;
            pitch = mode == CameraViewMode.FirstPerson ? 0f : 15f;
        }

        cam.nearClipPlane = mode == CameraViewMode.FirstPerson ? firstPersonNearClip : originalNearClip;

        Cursor.lockState = mode == CameraViewMode.Original ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = mode == CameraViewMode.Original;
    }

    private void GetDesiredPose(out Vector3 position, out Quaternion rotation)
    {
        Quaternion lookRotation = Quaternion.Euler(pitch, yaw, 0f);

        switch (mode)
        {
            case CameraViewMode.ThirdPerson:
                position = headPoint.position - lookRotation * Vector3.forward * thirdPersonDistance;
                rotation = lookRotation;
                break;

            case CameraViewMode.FirstPerson:
                position = headPoint.position;
                rotation = lookRotation;
                break;

            default:
                position = originalFollowsPlayer
                    ? transform.position + originalOffset
                    : originalPosition;
                rotation = originalRotation;
                break;
        }
    }
}