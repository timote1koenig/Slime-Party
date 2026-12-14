using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Goes on each slime player prefab of the post-it game.
/// - Owner: reads Q / E (alternate) to shake.
/// - Server: owns the post-it slots and the carried count.
/// - Everyone: draws the post-its on the body and the wobble.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class PostItBody : NetworkBehaviour
{
    public const int SlotCount = 30;

    /// <summary>Every spawned body (server and clients).</summary>
    public static readonly List<PostItBody> All = new();

    [Header("Shake input (alternate the two keys)")]
    [SerializeField] private Key leftShakeKey = Key.Q;
    [SerializeField] private Key rightShakeKey = Key.E;

    [Header("Body shape (where post-its are placed)")]
    [SerializeField] private float bodyRadius = 0.48f;
    [SerializeField] private float bodyCenterHeight = 0.45f;
    [SerializeField] private float noteSize = 0.24f;
    [Tooltip("Bone that wobbles when shaking. Post-its are attached to it.")]
    [SerializeField] private string wobbleBoneName = "Body";

    [Header("Wobble")]
    [SerializeField] private float shakeTilt = 20f;
    [SerializeField] private float slapTilt = 40f;
    [SerializeField] private float wobbleReturnSpeed = 10f;

    // Slot value: 0 = empty, 1 = original yellow, 2..5 = stuck by player 1..4
    private readonly NetworkList<byte> slots = new();
    private readonly NetworkVariable<byte> carried = new();

    public int PlayerIndex => (int)(OwnerClientId % 4);
    public int Carried => carried.Value;

    public int NoteCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i] != PostItVisuals.Empty) count++;
            return count;
        }
    }

    // ---------- Server only ----------
    public double InvulnerableUntil { get; set; }
    public double NextStickTime { get; set; }
    private int shakeCounter;
    private double lastShakeTime;

    // ---------- Local visuals ----------
    private Key lastKey = Key.None;
    private readonly GameObject[] noteVisuals = new GameObject[SlotCount];
    private readonly List<GameObject> carryVisuals = new();
    private Vector3[] slotPositions;
    private Quaternion[] slotRotations;
    private Transform notesRoot;
    private Transform wobbleBone;
    private Vector3 wobbleAxisLocal = Vector3.forward;
    private Quaternion appliedWobble = Quaternion.identity;
    private float tilt;

    // ------------------------------------------------------------------
    // Network lifecycle
    // ------------------------------------------------------------------

    public override void OnNetworkSpawn()
    {
        All.Add(this);

        BuildSlotLayout();
        CreateNotesRoot();

        slots.OnListChanged += OnSlotsChanged;
        carried.OnValueChanged += OnCarriedChanged;

        if (IsServer && slots.Count == 0)
            ServerFillStartingNotes();

        RefreshAllNotes();
        RefreshCarry();
    }

    public override void OnNetworkDespawn()
    {
        All.Remove(this);
        slots.OnListChanged -= OnSlotsChanged;
        carried.OnValueChanged -= OnCarriedChanged;
        UndoWobble();
    }

    public override void OnDestroy()
    {
        All.Remove(this);
        base.OnDestroy();
    }

    private void ServerFillStartingNotes()
    {
        for (int i = 0; i < SlotCount; i++)
            slots.Add(PostItVisuals.Empty);

        int start = PostItGameHandler.Instance != null ? PostItGameHandler.Instance.StartingPostIts : 12;
        start = Mathf.Clamp(start, 0, SlotCount);

        var order = new List<int>();
        for (int i = 0; i < SlotCount; i++) order.Add(i);
        for (int i = 0; i < start; i++)
        {
            int pick = Random.Range(i, order.Count);
            (order[i], order[pick]) = (order[pick], order[i]);
            slots[order[i]] = PostItVisuals.Original;
        }
    }

    // ------------------------------------------------------------------
    // Input (owner)
    // ------------------------------------------------------------------

    private void Update()
    {
        UndoWobble();

        if (IsSpawned && IsOwner)
            ReadShakeInput();

        tilt = Mathf.Lerp(tilt, 0f, Time.deltaTime * wobbleReturnSpeed);
    }

    private void LateUpdate()
    {
        ApplyWobble();
    }

    private void ReadShakeInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        PostItGameHandler handler = PostItGameHandler.Instance;
        if (handler == null || !handler.IsPlaying) return;

        if (keyboard[leftShakeKey].wasPressedThisFrame) TryShake(leftShakeKey, -1);
        if (keyboard[rightShakeKey].wasPressedThisFrame) TryShake(rightShakeKey, 1);
    }

    private void TryShake(Key key, sbyte direction)
    {
        // Pressing the same key twice does nothing: you have to alternate.
        if (key == lastKey) return;
        lastKey = key;

        Wobble(direction * shakeTilt);   // instant feedback for the owner
        ShakeRpc(direction);
    }

    [Rpc(SendTo.Server)]
    private void ShakeRpc(sbyte direction, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;

        PostItGameHandler handler = PostItGameHandler.Instance;
        if (handler == null || !handler.IsPlaying) return;

        double now = NetworkManager.ServerTime.Time;
        if (now - lastShakeTime < handler.MinShakeInterval) return;   // anti macro
        lastShakeTime = now;

        ShakeFxRpc(direction);

        shakeCounter++;
        if (shakeCounter < handler.ShakesPerPostIt) return;
        shakeCounter = 0;

        ServerDropOne(handler);
    }

    [Rpc(SendTo.NotOwner)]
    private void ShakeFxRpc(sbyte direction)
    {
        Wobble(direction * shakeTilt);
    }

    // ------------------------------------------------------------------
    // Server API (called by PostItGameHandler)
    // ------------------------------------------------------------------

    private void ServerDropOne(PostItGameHandler handler)
    {
        var occupied = new List<int>();
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] != PostItVisuals.Empty) occupied.Add(i);

        if (occupied.Count == 0) return;

        int slot = occupied[Random.Range(0, occupied.Count)];
        byte code = slots[slot];
        slots[slot] = PostItVisuals.Empty;

        handler.ServerSpawnGround(transform.position, code);
    }

    public bool ServerTryAddNote(byte code)
    {
        if (!IsServer) return false;

        var empty = new List<int>();
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] == PostItVisuals.Empty) empty.Add(i);

        if (empty.Count == 0) return false;

        slots[empty[Random.Range(0, empty.Count)]] = code;
        return true;
    }

    public void ServerAddCarried(int delta)
    {
        if (!IsServer) return;
        carried.Value = (byte)Mathf.Clamp(carried.Value + delta, 0, 255);
    }

    [Rpc(SendTo.Everyone)]
    public void SlapFxRpc(sbyte direction)
    {
        Wobble(direction * slapTilt);
    }

    // ------------------------------------------------------------------
    // Post-it visuals
    // ------------------------------------------------------------------

    private void BuildSlotLayout()
    {
        slotPositions = new Vector3[SlotCount];
        slotRotations = new Quaternion[SlotCount];

        const float goldenAngle = 2.39996323f;
        var random = new System.Random(12345);

        for (int i = 0; i < SlotCount; i++)
        {
            // Points spread over the upper part of a sphere (fibonacci sphere).
            float y = Mathf.Lerp(0.92f, -0.25f, (i + 0.5f) / SlotCount);
            float ring = Mathf.Sqrt(1f - y * y);
            float angle = i * goldenAngle;
            Vector3 normal = new Vector3(Mathf.Cos(angle) * ring, y, Mathf.Sin(angle) * ring).normalized;

            slotPositions[i] = Vector3.up * bodyCenterHeight + normal * bodyRadius;

            Vector3 upHint = Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up;
            float roll = (float)(random.NextDouble() * 50.0 - 25.0);
            // Quad front face (-Z) points outward.
            slotRotations[i] = Quaternion.LookRotation(-normal, upHint) * Quaternion.Euler(0f, 0f, roll);
        }
    }

    private void CreateNotesRoot()
    {
        if (notesRoot != null) return;

        notesRoot = new GameObject("PostIts").transform;
        notesRoot.SetParent(transform, false);

        wobbleBone = FindDeep(transform, wobbleBoneName);
        if (wobbleBone != null)
        {
            // Stick the post-its to the bone so they follow the animation.
            notesRoot.SetParent(wobbleBone, true);
            wobbleAxisLocal = wobbleBone.InverseTransformDirection(transform.forward).normalized;
        }
    }

    private void OnSlotsChanged(NetworkListEvent<byte> change)
    {
        if (change.Type == NetworkListEvent<byte>.EventType.Value)
            UpdateSlot(change.Index);
        else
            RefreshAllNotes();
    }

    private void RefreshAllNotes()
    {
        for (int i = 0; i < SlotCount; i++)
            UpdateSlot(i, playFx: false);
    }

    private void UpdateSlot(int index, bool playFx = true)
    {
        if (index < 0 || index >= SlotCount || notesRoot == null) return;

        byte code = index < slots.Count ? slots[index] : PostItVisuals.Empty;
        GameObject visual = noteVisuals[index];

        if (code == PostItVisuals.Empty)
        {
            if (visual == null) return;

            noteVisuals[index] = null;
            if (playFx) StartCoroutine(FallOff(visual));
            else Destroy(visual);
            return;
        }

        if (visual == null)
        {
            visual = PostItVisuals.CreateNote($"PostIt_{index}", notesRoot, noteSize, code);
            // Slot layout is relative to the slime root.
            visual.transform.SetPositionAndRotation(
                transform.TransformPoint(slotPositions[index]),
                transform.rotation * slotRotations[index]);
            noteVisuals[index] = visual;
        }
        else
        {
            PostItVisuals.SetCode(visual, code);
        }
    }

    private IEnumerator FallOff(GameObject note)
    {
        Transform t = note.transform;
        t.SetParent(null, true);
        Destroy(note, 1f);   // safety if this object is despawned

        Vector3 outward = (t.position - (transform.position + Vector3.up * bodyCenterHeight)).normalized;
        Vector3 velocity = outward * 3f + Vector3.up * 2.5f;
        Vector3 spin = Random.insideUnitSphere * 720f;
        Vector3 startScale = t.localScale;

        const float duration = 0.6f;
        for (float time = 0f; time < duration && note != null; time += Time.deltaTime)
        {
            velocity += Physics.gravity * Time.deltaTime;
            t.position += velocity * Time.deltaTime;
            t.Rotate(spin * Time.deltaTime, Space.World);
            t.localScale = startScale * (1f - time / duration);
            yield return null;
        }

        if (note != null) Destroy(note);
    }

    private void OnCarriedChanged(byte previous, byte current) => RefreshCarry();

    private void RefreshCarry()
    {
        if (notesRoot == null) return;

        int count = carried.Value;

        while (carryVisuals.Count > count)
        {
            Destroy(carryVisuals[^1]);
            carryVisuals.RemoveAt(carryVisuals.Count - 1);
        }

        while (carryVisuals.Count < count)
        {
            int i = carryVisuals.Count;
            GameObject note = PostItVisuals.CreateNote($"Carried_{i}", transform, noteSize * 1.4f,
                PostItVisuals.PlayerCode(PlayerIndex));
            note.transform.localPosition = Vector3.up * (bodyCenterHeight + bodyRadius + 0.25f + i * 0.07f);
            note.transform.localRotation = Quaternion.Euler(90f, i * 23f, 0f);   // flat, facing up
            carryVisuals.Add(note);
        }
    }

    // ------------------------------------------------------------------
    // Wobble (applied after the Animator, removed before the next frame)
    // ------------------------------------------------------------------

    private void Wobble(float amount)
    {
        tilt = amount;
    }

    private void UndoWobble()
    {
        if (wobbleBone != null)
            wobbleBone.localRotation *= Quaternion.Inverse(appliedWobble);
        else if (notesRoot != null)
            notesRoot.localRotation = Quaternion.identity;

        appliedWobble = Quaternion.identity;
    }

    private void ApplyWobble()
    {
        if (Mathf.Abs(tilt) < 0.01f) return;

        Quaternion wobble = Quaternion.AngleAxis(tilt, wobbleAxisLocal);

        if (wobbleBone != null)
        {
            wobbleBone.localRotation *= wobble;
            appliedWobble = wobble;
        }
        else if (notesRoot != null)
        {
            notesRoot.localRotation = Quaternion.AngleAxis(tilt, Vector3.forward);
        }
    }

    private static Transform FindDeep(Transform parent, string childName)
    {
        if (string.IsNullOrEmpty(childName)) return null;

        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}
