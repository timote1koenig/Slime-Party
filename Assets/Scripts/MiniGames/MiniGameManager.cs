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

    private readonly List<NetworkObject> spawnedCharacters = new();

    private bool hasSpawned = false;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        Debug.Log("MiniGameManager : waiting for client loading.");

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted
            += HandleLoadEventCompleted;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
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
        {
            EndMiniGame();
        }
    }

    private IEnumerator SpawnPlayersWhenReady()
    {
        if (SpawnProvider == null)
        {
            Debug.LogError(
                "SpawnPointProvider is missing or does not implement ISpawnPointProvider!"
            );
            yield break;
        }

        yield return new WaitUntil(() => SpawnProvider.IsReady);

        SpawnPlayers();
    }

    private void EndMiniGame()
    {
        if (!IsServer)
            return;

        Debug.Log("End of mini-game !");

        DespawnPlayers();

        NetworkManager.Singleton.SceneManager.LoadScene(
            "MultiplayerScene",
            LoadSceneMode.Single
        );
    }


    private void HandleLoadEventCompleted(
        string sceneName,
        LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (!IsServer)
            return;

        if (sceneName != gameObject.scene.name)
            return;

        if (hasSpawned)
            return;

        Debug.Log(
            $"Load completed : {sceneName} | " +
            $"Synchronized clients : {clientsCompleted.Count} | " +
            $"Timeouts : {clientsTimedOut.Count}"
        );

        if (clientsTimedOut.Count > 0)
        {
            Debug.LogError("Some clients have not completed the loading.");
            return;
        }

        StartCoroutine(SpawnPlayersWhenReady());
    }

    private void SpawnPlayers()
    {
        Transform[] spawnPoints = SpawnProvider.SpawnPoints;
        if (character1Prefab == null || character2Prefab == null || character3Prefab == null || character4Prefab == null)
        {
            Debug.LogError("Character Prefab not assigned !");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("No spawn points configured !");
            return;
        }

        var connectedClients =
            NetworkManager.Singleton.ConnectedClientsIds;

        int index = 0;

        foreach (ulong clientId in connectedClients)
        {
            var client =
                NetworkManager.Singleton.ConnectedClients[clientId];

            if (client.PlayerObject == null)
            {
                Debug.LogError(
                    $"PlayerObject not found for {clientId}"
                );
                continue;
            }

            Transform spawnPoint =
                spawnPoints[index % spawnPoints.Length];

            Debug.Log(
                $"[MINIGAME SPAWN] Client {clientId} | " +
                $"Spawn position: {spawnPoint.position}"
            );

            GameObject character = Instantiate(
                GetCharacterPrefab(clientId),
                spawnPoint.position,
                spawnPoint.rotation
            );

            NetworkObject networkObject =
                character.GetComponent<NetworkObject>();

            if (networkObject == null)
            {
                Debug.LogError("NetworkObject not found !");
                Destroy(character);
                continue;
            }

            Debug.Log("Spawning character for player " + clientId + " with position " + spawnPoint.position);

            networkObject.SpawnWithOwnership(clientId, true);

            spawnedCharacters.Add(networkObject);

            Debug.Log(
                $"Character created for player {clientId} " +
                $"| NetworkObjectId : {networkObject.NetworkObjectId}"
            );

            index++;
        }

        hasSpawned = true;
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
    }
}
