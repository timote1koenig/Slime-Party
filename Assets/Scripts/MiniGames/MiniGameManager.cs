using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MiniGameManager : NetworkBehaviour
{
    [Header("Spawn Provider")]
    [SerializeField] private MonoBehaviour spawnPointProvider;

    private ISpawnPointProvider SpawnProvider =>
        spawnPointProvider as ISpawnPointProvider;

    [Header("Character")]
    [SerializeField] private GameObject character1Prefab;
    [SerializeField] private GameObject character2Prefab;
    [SerializeField] private GameObject character3Prefab;
    [SerializeField] private GameObject character4Prefab;

    [Header("Maze")]
    [SerializeField] private MazeBuilder mazeBuilder;

    private readonly List<NetworkObject> spawnedCharacters = new();

    private bool hasSpawned;
    private bool isSpawning;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        Debug.Log("[MINIGAME] Server initialized.");

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted
            += HandleLoadEventCompleted;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening &&
            IsServer)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted
                -= HandleLoadEventCompleted;
        }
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

        if (mazeBuilder == null)
        {
            Debug.LogError("[MINIGAME] MazeBuilder is missing!");
            return;
        }

        isSpawning = true;

        GenerateMultiplayerMaze();
        StartCoroutine(WaitForMazeAndSpawn());
    }

    private void GenerateMultiplayerMaze()
    {
        int randomSeed = Random.Range(1, int.MaxValue);

        Debug.Log($"[MAZE] Generated seed: {randomSeed}");

        // Generate the maze on the server.
        mazeBuilder.GenerateWithSeed(randomSeed);

        // Send the same seed to every client.
        GenerateMazeClientRpc(randomSeed);
    }

    [ClientRpc]
    private void GenerateMazeClientRpc(int receivedSeed)
    {
        if (IsServer)
            return;

        Debug.Log($"[MAZE] Received seed: {receivedSeed}");

        mazeBuilder.GenerateWithSeed(receivedSeed);
    }

    private IEnumerator WaitForMazeAndSpawn()
    {
        yield return mazeBuilder.WaitUntilReady();

        Debug.Log("[MINIGAME] Server maze is ready.");

        // Small additional safety margin.
        yield return new WaitForSeconds(0.5f);

        SpawnPlayers();
    }

    private void SpawnPlayers()
    {
        if (!IsServer || hasSpawned)
            return;

        if (SpawnProvider == null)
        {
            Debug.LogError("[MINIGAME] Invalid SpawnPointProvider!");
            isSpawning = false;
            return;
        }

        Transform[] spawnPoints = SpawnProvider.SpawnPoints;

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

        var connectedClients =
            new List<ulong>(NetworkManager.Singleton.ConnectedClientsIds);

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

            Vector3 spawnPosition = spawnPoint.position;
            Quaternion spawnRotation = spawnPoint.rotation;

            Debug.Log(
                $"[MINIGAME SPAWN] Client {clientId} | " +
                $"Spawn index: {i} | Position: {spawnPosition}"
            );

            GameObject character = Instantiate(
                GetCharacterPrefab(clientId),
                spawnPosition,
                spawnRotation
            );

            NetworkObject networkObject =
                character.GetComponent<NetworkObject>();

            if (networkObject == null)
            {
                Debug.LogError(
                    $"[MINIGAME] NetworkObject missing on {character.name}!"
                );

                Destroy(character);
                continue;
            }

            Debug.Log(
                $"[SPAWN BEFORE] Client {clientId} | " +
                $"Position: {character.transform.position}"
            );

            networkObject.Spawn(true);

            spawnedCharacters.Add(networkObject);

            StartCoroutine(TransferOwnershipNextFrame(networkObject, clientId));

            Debug.Log(
                $"[SPAWN AFTER] Client {clientId} | " +
                $"NetworkObjectId: {networkObject.NetworkObjectId} | " +
                $"Position: {character.transform.position}"
            );

            StartCoroutine(CheckSpawnPosition(networkObject, clientId, spawnPosition));
        }

        isSpawning = false;
    }

    private IEnumerator TransferOwnershipNextFrame(
    NetworkObject networkObject,
    ulong clientId)
    {
        yield return null;

        if (networkObject == null || !networkObject.IsSpawned)
            yield break;

        if (!NetworkManager.Singleton.ConnectedClients.ContainsKey(clientId))
        {
            networkObject.Despawn(true);
            yield break;
        }

        networkObject.ChangeOwnership(clientId);

        Debug.Log(
            $"[OWNERSHIP] NetworkObject {networkObject.NetworkObjectId} " +
            $"transferred to Client {clientId} | " +
            $"Position: {networkObject.transform.position}"
        );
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
        {
            if (character != null && character.IsSpawned)
                character.Despawn(true);
        }

        spawnedCharacters.Clear();

        hasSpawned = false;
        isSpawning = false;
    }
}
