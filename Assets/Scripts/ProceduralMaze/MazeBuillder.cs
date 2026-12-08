using System;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.AI;
using System.Collections;
using Unity.AI.Navigation;
using System.Collections.Generic;

public class MazeBuilder : MonoBehaviour
{
    public bool IsReady { get; private set; } = false;

    [Header("Maze Settings")]
    [SerializeField] private int width = 30;
    [SerializeField] private int height = 30;
    [SerializeField] private int seed = 12345;

    [SerializeField, Range(0f, 1f)]
    private float braidChance = 0.65f;

    [SerializeField, Range(0f, 1f)]
    private float extraLoopChance = 0.08f;

    [Header("Geometry")]
    [SerializeField] private float cellSize = 4f;
    [SerializeField] private float wallHeight = 3f;
    [SerializeField] private float wallThickness = 0.2f;

    [Header("Prefabs")]
    [SerializeField] private GameObject floorPrefab;
    [SerializeField] private GameObject wallPrefab;

    [Header("NavMesh")]
    [Tooltip("PhysicsColliders needs colliders on the floor/wall prefabs. Use RenderMeshes if they have none.")]
    [SerializeField] private NavMeshCollectGeometry navMeshGeometry = NavMeshCollectGeometry.PhysicsColliders;

    [Header("Camera Animation")]
    [SerializeField] private MazeCameraAnimator cameraAnimator;

    [Header("Zombie Spawn")]
    [SerializeField] private List<GameObject> playersPrefab;

    [Header("Player Spawn Points")]
    [SerializeField] private Transform[] playerSpawnTransforms = new Transform[4];

    private static readonly WaitForSeconds _mazeBuilderWaitForSeconds = new(0.005f);

    private Transform generatedRoot;
    private NavMeshSurface surface;
    private List<Vector2Int> spawnCells;

    public event Action OnMazeReady;

    // GUI debugging
    public int Width => width;
    public int Height => height;
    public int Seed => seed;

    public float BraidChance => braidChance;
    public float ExtraLoopChance => extraLoopChance;

    public float CellSize => cellSize;
    public float WallHeight => wallHeight;

    public NavMeshSurface NavMeshSurface => surface;

    public Transform[] GenerateWithSeed(int receivedSeed)
    {
        seed = receivedSeed;

        Debug.Log($"[MAZE] Generating maze with seed: {seed}");

        return Generate(
            width,
            height,
            seed,
            braidChance,
            extraLoopChance
        );
    }

    public IEnumerator WaitUntilReady()
    {
        yield return new WaitUntil(() => IsReady);
    }

    public Transform[] Generate(
        int width,
        int height,
        int seed,
        float braidChance,
        float extraLoopChance)
    {
        if (floorPrefab == null || wallPrefab == null)
        {
            Debug.LogError("MazeBuilder: Missing prefabs.");
            return new Transform[] { null, null, null, null };
        }

        if (playerSpawnTransforms == null || playerSpawnTransforms.Length != 4)
        {
            Debug.LogError("MazeBuilder: Exactly 4 player spawn transforms are required.");
            return new Transform[] { null, null, null, null };
        }

        foreach (Transform spawn in playerSpawnTransforms)
        {
            if (spawn == null)
            {
                Debug.LogError("MazeBuilder: A player spawn transform is missing.");
                return new Transform[] { null, null, null, null };
            }
        }

        IsReady = false;

        this.seed = seed;

        ClearPreviousMaze();

        MazeData maze = MazeGenerator.Generate(
            width,
            height,
            seed,
            braidChance,
            extraLoopChance
        );

        generatedRoot = new GameObject("GeneratedMaze").transform;
        generatedRoot.SetParent(transform, false);

        // NavMeshSurface on the generated root
        surface = generatedRoot.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = navMeshGeometry;

        Vector3 center = new(
            (width * cellSize) / 2f - (cellSize / 2f),
            0f,
            (height * cellSize) / 2f - (cellSize / 2f)
        );

        // Generate enough positions for players AND zombies
        int totalSpawnCount = 4 + playersPrefab.Count;

        spawnCells = MazeGenerator.GenerateSpawns(maze, totalSpawnCount, seed, 8, 2);

        if (cameraAnimator != null)
            cameraAnimator.BeginOrbit(center);

        StartCoroutine(BuildMaze(maze, width, height, center));
        return playerSpawnTransforms;
    }

    private IEnumerator BuildMaze(MazeData maze, int width, int height, Vector3 center)
    {
        CreateFloor(center, width, height);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                yield return _mazeBuilderWaitForSeconds;

                Vector3 cellPosition = transform.position + new Vector3(x * cellSize, 0f, z * cellSize);

                MazeWall walls = maze.GetCell(x, z).Walls;

                if (z == height - 1 || (walls & MazeWall.North) != 0)
                    CreateWall(cellPosition + Vector3.forward * (cellSize / 2f), Quaternion.identity);
                if (x == width - 1 || (walls & MazeWall.East) != 0)
                    CreateWall(cellPosition + Vector3.right * (cellSize / 2f), Quaternion.Euler(0f, 90f, 0f));
                if (z == 0)
                    CreateWall(cellPosition - Vector3.forward * (cellSize / 2f), Quaternion.identity);
                if (x == 0)
                    CreateWall(cellPosition - Vector3.right * (cellSize / 2f), Quaternion.Euler(0f, 90f, 0f));
            }
        }

        // Build NavMesh
        surface.BuildNavMesh();

        // Position the 4 player spawn transforms
        for (int i = 0; i < playerSpawnTransforms.Length; i++)
        {
            Transform spawn = playerSpawnTransforms[i];

            Vector3 spawnPosition = transform.position + new Vector3(
                spawnCells[i].x * cellSize,
                0f,
                spawnCells[i].y * cellSize
            );

            spawn.SetPositionAndRotation(spawnPosition, Quaternion.identity);
            Debug.Log($"Player Spawn {i + 1} positioned at {spawnPosition}");
        }

        // Spawn zombies
        if (NetworkManager.Singleton.IsServer)
        {
            for (int i = 0; i < playersPrefab.Count; i++)
            {
                if (playersPrefab[i] == null)
                {
                    Debug.LogWarning($"Zombie prefab {i} is null.");
                    continue;
                }

                int spawnIndex = 4 + i;

                Vector3 zombiePosition = transform.position + new Vector3(
                    spawnCells[spawnIndex].x * cellSize,
                    0f,
                    spawnCells[spawnIndex].y * cellSize
                );

                GameObject zombie = Instantiate(
                    playersPrefab[i],
                    zombiePosition,
                    Quaternion.identity
                );
                
                if (!zombie.TryGetComponent<NetworkObject>(out var networkObject))
                {
                    Debug.LogError($"Zombie prefab {playersPrefab[i].name} has no NetworkObject!");

                    Destroy(zombie);
                    continue;
                }

                networkObject.Spawn(true);

                Debug.Log(
                    $"[MAZE] Zombie spawned: {zombie.name} | " +
                    $"NetworkObjectId: {networkObject.NetworkObjectId}"
                );
            }
        }

        // Camera animation
        if (cameraAnimator != null)
            yield return StartCoroutine(cameraAnimator.FinishOrbit(playerSpawnTransforms[0], 2f));

        // Maze ready
        IsReady = true;

        Debug.Log("MazeBuilder: Maze generation completed!");

        OnMazeReady?.Invoke();
    }

    private GameObject CreateFloor(Vector3 position, int width, int height)
    {
        GameObject floor = Instantiate(
            floorPrefab,
            position,
            Quaternion.identity,
            generatedRoot
        );

        floor.transform.localScale = new Vector3(width * 0.4f, 0f, height * 0.4f);

        return floor;
    }

    private void CreateWall(Vector3 position, Quaternion rotation)
    {
        GameObject wall = Instantiate(
            wallPrefab,
            position + Vector3.up * (wallHeight / 2f),
            rotation,
            generatedRoot
        );

        wall.transform.localScale = new Vector3(cellSize, wallHeight, wallThickness);
    }

    private void ClearPreviousMaze()
    {
        Transform previous = transform.Find("GeneratedMaze");

        if (previous == null)
            return;

        if (Application.isPlaying)
            Destroy(previous.gameObject);
        else
            DestroyImmediate(previous.gameObject);
    }
}
