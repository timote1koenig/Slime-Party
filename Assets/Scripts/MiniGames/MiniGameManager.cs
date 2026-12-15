using UnityEngine;
using Unity.Netcode;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class MiniGameManager : NetworkBehaviour
{
    [Header("Mini Game")]
    [SerializeField] private MonoBehaviour miniGameSetup;
    [SerializeField] private MonoBehaviour miniGameHandler;

    private IMiniGameSetup MiniGameSetup => miniGameSetup as IMiniGameSetup;
    private IMiniGameHandler MiniGameHandler => miniGameHandler as IMiniGameHandler;

    [Header("Character")]
    [SerializeField] private GameObject character1Prefab;
    [SerializeField] private GameObject character2Prefab;
    [SerializeField] private GameObject character3Prefab;
    [SerializeField] private GameObject character4Prefab;

    private readonly List<NetworkObject> spawnedCharacters = new();

    private bool hasSpawned;
    private bool isSpawning;

    private static readonly WaitForSeconds _waitForSeconds0_5 = new(0.5f);

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        Debug.Log("[MINIGAME] Server initialized.");

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsServer)
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void Update()
    {
        if (!IsServer)
            return;

        if (UnityEngine.InputSystem.Keyboard.current == null)
            return;

        if (UnityEngine.InputSystem.Keyboard.current.bKey.wasPressedThisFrame)
            EndMiniGame();
    }

    private void HandleLoadEventCompleted(
        string sceneName,
        LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (!IsServer || sceneName != gameObject.scene.name)
            return;

        if (hasSpawned || isSpawning)
        {
            Debug.LogWarning("[MINIGAME] Spawn already started. Ignoring event.");
            return;
        }

        Debug.Log(
            $"[MINIGAME] Load completed: {sceneName} | " +
            $"Clients: {clientsCompleted.Count} | " +
            $"Timeouts: {clientsTimedOut.Count}"
        );

        if (clientsTimedOut.Count > 0)
        {
            Debug.LogError("[MINIGAME] Some clients did not finish loading.");
            return;
        }

        if (MiniGameSetup == null)
        {
            string linked = miniGameSetup == null ? "NOTHING" : miniGameSetup.GetType().Name;
            Debug.LogError(
                $"[MINIGAME] Invalid setup. Linked: {linked} | " +
                $"Manager: {name} | Scene: {gameObject.scene.name}", this);
            return;
        }

        if (MiniGameHandler == null)
        {
            Debug.LogError("[MINIGAME] Mini-game handler is missing or does not implement IMiniGameHandler.");
            return;
        }

        isSpawning = true;

        int seed = Random.Range(1, int.MaxValue);
        Debug.Log($"[MINIGAME] Setup seed: {seed}");
        MiniGameSetup.Setup(seed);
        SetupMiniGameClientRpc(seed);
        StartCoroutine(WaitForMiniGameAndSpawn());
    }

    [ClientRpc]
    private void SetupMiniGameClientRpc(int seed)
    {
        if (IsServer)
            return;

        if (MiniGameSetup == null)
        {
            Debug.LogError("[MINIGAME] Mini-game setup is missing or does not implement IMiniGameSetup.");
            return;
        }

        MiniGameSetup.Setup(seed);
    }

    public void RequestBombPass()
    {
        RequestBombPassRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void RequestBombPassRpc(RpcParams rpcParams = default)
    {
        if (MiniGameHandler is BombMazeMiniGameHandler bombHandler)
            bombHandler.TryPassBomb(rpcParams.Receive.SenderClientId);
    }

    [ClientRpc]
    public void SetBombCarrierClientRpc(ulong clientId)
    {
        if (MiniGameHandler is BombMazeMiniGameHandler bombHandler)
            bombHandler.SetBombCarrier(clientId);
    }

    [ClientRpc]
    public void BombExplodedClientRpc(ulong loserClientId, Vector3 explosionPosition)
    {
        if (MiniGameHandler is BombMazeMiniGameHandler bombHandler)
            bombHandler.HandleBombExploded(loserClientId, explosionPosition);
    }

    private IEnumerator WaitForMiniGameAndSpawn()
    {
        Debug.Log("[MINIGAME] Waiting for mini-game setup to be ready..." + MiniGameSetup.IsReady);

        yield return new WaitUntil(() => MiniGameSetup.IsReady);

        Debug.Log("[MINIGAME] Level setup is ready.");

        // Small additional safety margin.
        yield return _waitForSeconds0_5;

        SpawnPlayers();
    }

    private void SpawnPlayers()
    {
        if (!IsServer || hasSpawned)
            return;

        Transform[] spawnPoints = MiniGameSetup.SpawnPoints;

        if (spawnPoints == null || spawnPoints.Length < 4)
        {
            Debug.LogError("[MINIGAME] At least 4 spawn points are required!");
            isSpawning = false;
            return;
        }

        if (character1Prefab == null ||
            character2Prefab == null ||
            character3Prefab == null ||
            character4Prefab == null)
        {
            Debug.LogError("[MINIGAME] Character prefab missing!");
            isSpawning = false;
            return;
        }

        var connectedClients = new List<ulong>(NetworkManager.Singleton.ConnectedClientsIds);

        // Make the assignment deterministic.
        connectedClients.Sort();

        if (connectedClients.Count > spawnPoints.Length)
        {
            Debug.LogError(
                $"[MINIGAME] Not enough spawn points: " +
                $"{spawnPoints.Length} for {connectedClients.Count} clients."
            );
            isSpawning = false;
            return;
        }

        // Set this before spawning to prevent duplicate calls.
        hasSpawned = true;

        Debug.Log($"[MINIGAME] Spawning {connectedClients.Count} players.");

        for (int i = 0; i < connectedClients.Count; i++)
        {
            ulong clientId = connectedClients[i];

            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(
                    clientId, out var client))
            {
                Debug.LogWarning($"[MINIGAME] Client {clientId} disconnected.");
                continue;
            }

            if (client.PlayerObject == null)
            {
                Debug.LogError(
                    $"[MINIGAME] PlayerObject missing for client {clientId}."
                );
                continue;
            }

            Transform spawnPoint = spawnPoints[i];

            if (spawnPoint == null)
            {
                Debug.LogError($"[MINIGAME] Spawn point {i} is null.");
                continue;
            }

            spawnPoint.GetPositionAndRotation(out Vector3 spawnPosition, out Quaternion spawnRotation);
            Debug.Log(
                $"[MINIGAME SPAWN] Client {clientId} | " +
                $"Spawn index: {i} | Position: {spawnPosition}"
            );

            GameObject character = Instantiate(
                GetCharacterPrefab(clientId),
                spawnPosition,
                spawnRotation
            );
            
            if (!character.TryGetComponent<NetworkObject>(out var networkObject))
            {
                Debug.LogError($"[MINIGAME] NetworkObject missing on {character.name}!");

                Destroy(character);
                continue;
            }

            Debug.Log(
                $"[SPAWN BEFORE] Client {clientId} | " +
                $"Position: {character.transform.position}"
            );

            networkObject.SpawnWithOwnership(clientId, true);

            spawnedCharacters.Add(networkObject);

            Debug.Log(
                $"[SPAWN AFTER] Client {clientId} | " +
                $"NetworkObjectId: {networkObject.NetworkObjectId} | " +
                $"Position: {character.transform.position}"
            );

            StartCoroutine(CheckSpawnPosition(networkObject, clientId, spawnPosition));
        }

        MiniGameHandler.StartMiniGame();
        isSpawning = false;
    }

    private IEnumerator CheckSpawnPosition(
        NetworkObject networkObject,
        ulong clientId,
        Vector3 expectedPosition)
    {
        // Check immediately after the current frame.
        yield return null;

        if (networkObject == null)
            yield break;

        Debug.Log(
            $"[SPAWN CHECK 1 FRAME] Client {clientId} | " +
            $"Expected: {expectedPosition} | " +
            $"Actual: {networkObject.transform.position}"
        );

        // Check again after one second.
        yield return new WaitForSeconds(1f);

        if (networkObject == null)
            yield break;

        Debug.Log(
            $"[SPAWN CHECK 1 SEC] Client {clientId} | " +
            $"Expected: {expectedPosition} | " +
            $"Actual: {networkObject.transform.position}"
        );
    }

    private GameObject GetCharacterPrefab(ulong clientId)
    {
        int index = (int)(clientId % 4);

        return index switch
        {
            0 => character1Prefab,
            1 => character2Prefab,
            2 => character3Prefab,
            3 => character4Prefab,
            _ => character1Prefab
        };
    }

    private void EndMiniGame()
    {
        if (!IsServer)
            return;

        Debug.Log("[MINIGAME] End of mini-game!");

        DespawnPlayers();

        NetworkManager.Singleton.SceneManager.LoadScene(
            "MultiplayerScene",
            LoadSceneMode.Single
        );
    }

    public void DespawnPlayers()
    {
        if (!IsServer)
            return;

        foreach (NetworkObject character in spawnedCharacters)
            if (character != null && character.IsSpawned)
                character.Despawn(true);

        spawnedCharacters.Clear();

        hasSpawned = false;
        isSpawning = false;
    }
}
