using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu: Slime Party > Post-it Game > Build Everything
/// Creates the 4 networked player prefabs, builds the desk map, the game systems
/// and the HUD inside PostItGame.unity. Safe to run again (it rebuilds its own objects).
/// </summary>
public static class PostItSceneBuilder
{
    private const string RootFolder = "Assets/PostIt-Game";
    private const string MaterialFolder = RootFolder + "/Meterials/Generated";
    private const string PrefabFolder = RootFolder + "/Prefabs/Player";
    private const string ScenePath = RootFolder + "/Scenes/PostItGame.unity";
    private const string NetworkPrefabsListPath = "Assets/NetworkPrefabsList.asset";

    private const string MapRootName = "PostIt_Map";
    private const string SystemsRootName = "PostIt_Systems";
    private const string HudRootName = "PostIt_HUD";
    private const string OldRootName = "_OldPrototype (disabled)";

    // Slimes are bigger in this mini game so they read well from the top camera.
    private const float PlayerScale = 1.5f;
    private const float PlayerWalkSpeed = 5f;
    private const float PlayerSprintSpeed = 8f;

    // Same colors / order as the other mini games (MiniGameManager character 1..4).
    private static readonly string[] BaseSlimePrefabs =
    {
        "Assets/Prefabs/Player/BlueSlime.prefab",
        "Assets/Prefabs/Player/CyanSlime.prefab",
        "Assets/Prefabs/Player/PinkSlime.prefab",
        "Assets/Prefabs/Player/PurpleSlime.prefab",
    };

    private static readonly Vector3[] SpawnPositions =
    {
        new(-4f, 0.05f, -3.2f),
        new(4f, 0.05f, -3.2f),
        new(-1.8f, 0.05f, 1.6f),
        new(4.2f, 0.05f, 1.6f),
    };

    private static readonly Dictionary<string, Material> MaterialCache = new();

    [MenuItem("Slime Party/Post-it Game/Build Everything")]
    public static void BuildEverything()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GameObject[] playerPrefabs = CreatePlayerPrefabs();
        if (playerPrefabs == null)
            return;

        Scene scene = OpenOrCreateScene();
        BuildScene(scene, playerPrefabs);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("Post-it Game",
            "Done!\n\n" +
            "- 4 player prefabs in " + PrefabFolder + "\n" +
            "- Desk map, game systems and HUD in PostItGame.unity\n" +
            "- Scene added to Build Settings\n\n" +
            "To test: add \"PostItGame\" to MiniGameLauncher's list in MultiplayerScene, then play from MultiplayerScene.",
            "OK");
    }

    // ------------------------------------------------------------------
    // Player prefabs
    // ------------------------------------------------------------------

    private static GameObject[] CreatePlayerPrefabs()
    {
        EnsureFolder(PrefabFolder);
        var result = new GameObject[BaseSlimePrefabs.Length];

        for (int i = 0; i < BaseSlimePrefabs.Length; i++)
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseSlimePrefabs[i]);
            if (basePrefab == null)
            {
                EditorUtility.DisplayDialog("Post-it Game", "Missing prefab:\n" + BaseSlimePrefabs[i] +
                    "\n\nDid you update your branch from main?", "OK");
                return null;
            }

            string path = $"{PrefabFolder}/{basePrefab.name}PostIt.prefab";

            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                // Prefab variant of the team's slime.
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                instance.name = basePrefab.name + "PostIt";
                ConfigurePlayer(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, path);
                Object.DestroyImmediate(instance);
            }
            else
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                ConfigurePlayer(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
            }

            result[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        RegisterNetworkPrefabs(result);
        return result;
    }

    private static void ConfigurePlayer(GameObject player)
    {
        if (!player.TryGetComponent<PostItBody>(out _))
            player.AddComponent<PostItBody>();

        player.transform.localScale = Vector3.one * PlayerScale;

        // Left click attack locks movement and middle click changes stance: not needed here.
        var movement = player.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            var so = new SerializedObject(movement);
            ClearReference(so, "attackAction");
            ClearReference(so, "toggleCombatAction");
            SetFloat(so, "walkSpeed", PlayerWalkSpeed);
            SetFloat(so, "sprintSpeed", PlayerSprintSpeed);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void ClearReference(SerializedObject so, string property)
    {
        SerializedProperty p = so.FindProperty(property);
        if (p != null) p.objectReferenceValue = null;
    }

    private static void SetFloat(SerializedObject so, string property, float value)
    {
        SerializedProperty p = so.FindProperty(property);
        if (p != null) p.floatValue = value;
    }

    private static void RegisterNetworkPrefabs(GameObject[] prefabs)
    {
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsListPath);
        if (list == null)
        {
            Debug.LogWarning($"[POST-IT] {NetworkPrefabsListPath} not found. Add the post-it player prefabs to the NetworkManager prefab list by hand.");
            return;
        }

        foreach (GameObject prefab in prefabs)
        {
            bool exists = false;
            foreach (NetworkPrefab entry in list.PrefabList)
                if (entry.Prefab == prefab) { exists = true; break; }

            if (!exists)
                list.Add(new NetworkPrefab { Prefab = prefab });
        }

        EditorUtility.SetDirty(list);
    }

    // ------------------------------------------------------------------
    // Scene
    // ------------------------------------------------------------------

    private static Scene OpenOrCreateScene()
    {
        if (File.Exists(ScenePath))
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        return scene;
    }

    private static void BuildScene(Scene scene, GameObject[] playerPrefabs)
    {
        MaterialCache.Clear();
        EnsureFolder(MaterialFolder);

        // Remove what this tool built last time.
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == MapRootName || root.name == SystemsRootName || root.name == HudRootName)
                Object.DestroyImmediate(root);

        Camera camera = FindRootComponent<Camera>(scene);
        Light sun = null;
        foreach (Light light in FindRootComponents<Light>(scene))
            if (light.type == LightType.Directional) { sun = light; break; }

        MoveOldObjectsAway(scene, camera, sun);

        Transform map = new GameObject(MapRootName).transform;
        BuildDesk(map);
        BuildProps(map);

        SetupCameraAndLight(camera, sun);
        BuildSystems(playerPrefabs, map);
        BuildHud();
    }

    /// <summary>Old test objects (capsule, plane...) are kept but disabled, so nothing is lost.</summary>
    private static void MoveOldObjectsAway(Scene scene, Camera camera, Light sun)
    {
        GameObject oldRoot = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == OldRootName) oldRoot = root;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == oldRoot) continue;
            if (camera != null && root == camera.gameObject) continue;
            if (sun != null && root == sun.gameObject) continue;

            if (oldRoot == null)
            {
                oldRoot = new GameObject(OldRootName);
                oldRoot.SetActive(false);
            }

            root.transform.SetParent(oldRoot.transform, true);
            Debug.Log($"[POST-IT] Moved old object '{root.name}' into '{OldRootName}'. Delete it when you don't need it.");
        }
    }

    // ------------------------------------------------------------------
    // Map
    // ------------------------------------------------------------------

    private static void BuildDesk(Transform map)
    {
        Material wood = Mat("Wood", new Color(0.62f, 0.43f, 0.27f), 0.35f);
        Material woodDark = Mat("WoodDark", new Color(0.36f, 0.23f, 0.14f), 0.3f);
        Material floor = Mat("Floor", new Color(0.30f, 0.28f, 0.33f), 0.1f);
        Material deskMat = Mat("DeskMat", new Color(0.17f, 0.31f, 0.30f), 0.05f);

        Transform desk = Group("Desk", map);
        Cube("DeskTop", desk, new Vector3(0f, -0.5f, 0f), new Vector3(26f, 1f, 18f), wood);
        Cube("DeskEdge", desk, new Vector3(0f, -0.6f, 0f), new Vector3(26.4f, 0.9f, 18.4f), woodDark, collider: false);

        foreach (Vector2 leg in new[] { new Vector2(-12f, -8f), new Vector2(12f, -8f), new Vector2(-12f, 8f), new Vector2(12f, 8f) })
            Cube("Leg", desk, new Vector3(leg.x, -7.6f, leg.y), new Vector3(1.2f, 14f, 1.2f), woodDark, collider: false);

        Cube("RoomFloor", map, new Vector3(0f, -15.1f, 0f), new Vector3(90f, 1f, 90f), floor, collider: false);
        Cube("DeskMat", desk, new Vector3(0f, 0.02f, -0.5f), new Vector3(17f, 0.04f, 11f), deskMat, collider: false);

        // Invisible walls so nobody falls off the desk.
        Transform walls = Group("InvisibleWalls", map);
        Wall(walls, new Vector3(0f, 2f, 9.5f), new Vector3(28f, 4f, 1f));
        Wall(walls, new Vector3(0f, 2f, -9.5f), new Vector3(28f, 4f, 1f));
        Wall(walls, new Vector3(13.5f, 2f, 0f), new Vector3(1f, 4f, 20f));
        Wall(walls, new Vector3(-13.5f, 2f, 0f), new Vector3(1f, 4f, 20f));
    }

    private static void BuildProps(Transform map)
    {
        Transform props = Group("Props", map);

        BuildKeyboard(props, new Vector3(-4.5f, 0f, -6.6f));
        BuildMonitor(props, new Vector3(0f, 0f, 7.6f));
        BuildMug(props, new Vector3(8f, 0f, 3f));
        BuildPencilCup(props, new Vector3(-9f, 0f, 3.5f));
        BuildLamp(props, new Vector3(-10.5f, 0f, 7f), new Vector3(-6f, 0f, 2f));

        Material white = Mat("Plastic White", new Color(0.93f, 0.93f, 0.9f), 0.6f);
        Material paper = Mat("Paper", new Color(0.97f, 0.97f, 0.94f), 0.05f);
        Material metal = Mat("Metal", new Color(0.70f, 0.72f, 0.76f), 0.8f);
        Material red = Mat("Red", new Color(0.82f, 0.18f, 0.22f), 0.5f);
        Material pink = Mat("Eraser Pink", new Color(1f, 0.6f, 0.7f), 0.2f);
        Material green = Mat("Notebook Green", new Color(0.30f, 0.55f, 0.40f), 0.2f);
        Material black = Mat("Black", new Color(0.07f, 0.07f, 0.09f), 0.6f);
        Material ruler = Mat("Ruler", new Color(0.95f, 0.82f, 0.45f), 0.3f);
        Material blue = Mat("Pen Blue", new Color(0.2f, 0.35f, 0.85f), 0.6f);
        Material phoneScreen = Mat("Phone Screen", new Color(0.1f, 0.15f, 0.3f), 0.9f, new Color(0.15f, 0.35f, 0.7f));

        // Mouse
        Prim(PrimitiveType.Sphere, "Mouse", props, new Vector3(3.2f, 0.22f, -6.4f), new Vector3(1.1f, 0.55f, 1.7f), white);

        // Stapler
        Cube("Stapler Base", props, new Vector3(2.6f, 0.175f, 5f), new Vector3(2.8f, 0.35f, 0.9f), metal, yaw: 20f);
        Cube("Stapler Top", props, new Vector3(2.6f, 0.6f, 5f), new Vector3(2.7f, 0.45f, 0.85f), red, yaw: 20f);

        // Post-it pads (obstacles and decoration)
        Cube("PostIt Pad Yellow", props, new Vector3(-2.2f, 0.25f, 3.9f), new Vector3(1.7f, 0.5f, 1.7f),
            Mat("Pad Yellow", new Color(1f, 0.88f, 0.25f), 0.1f), yaw: 10f);
        Cube("PostIt Pad Pink", props, new Vector3(10f, 0.2f, -2.5f), new Vector3(1.7f, 0.4f, 1.7f),
            Mat("Pad Pink", new Color(1f, 0.55f, 0.75f), 0.1f), yaw: -15f);
        Cube("PostIt Pad Green", props, new Vector3(-10.5f, 0.15f, -2f), new Vector3(1.5f, 0.3f, 1.5f),
            Mat("Pad Green", new Color(0.55f, 0.95f, 0.55f), 0.1f), yaw: 30f);

        // Notebook (low enough to walk on)
        Cube("Notebook Pages", props, new Vector3(-5.45f, 0.05f, 0.25f), new Vector3(5f, 0.1f, 3.7f), paper, yaw: 12f, collider: false);
        Cube("Notebook Cover", props, new Vector3(-5.5f, 0.08f, 0.2f), new Vector3(5.2f, 0.16f, 3.8f), green, yaw: 12f);

        // Loose papers, ruler, pen, phone (flat, walkable)
        Cube("Paper 1", props, new Vector3(5.5f, 0.005f, -1.5f), new Vector3(3f, 0.01f, 4f), paper, yaw: -20f, collider: false);
        Cube("Paper 2", props, new Vector3(6.2f, 0.012f, -0.8f), new Vector3(3f, 0.01f, 4f), paper, yaw: 15f, collider: false);
        Cube("Ruler", props, new Vector3(-1f, 0.04f, -4.6f), new Vector3(8f, 0.08f, 0.8f), ruler, yaw: 5f, collider: false);
        Beam("Pen", props, new Vector3(6.5f, 0.12f, -4.2f), new Vector3(9.5f, 0.12f, -3.6f), 0.18f, blue, collider: false);
        Cube("Phone", props, new Vector3(10f, 0.06f, -6f), new Vector3(1.6f, 0.12f, 3.2f), black, yaw: 25f, collider: false);
        Cube("Phone Screen", props, new Vector3(10f, 0.125f, -6f), new Vector3(1.45f, 0.01f, 3f), phoneScreen, yaw: 25f, collider: false);

        // Small obstacles
        Cube("Eraser", props, new Vector3(1.5f, 0.2f, -2.4f), new Vector3(1f, 0.4f, 0.6f), pink, yaw: 35f);
        Prim(PrimitiveType.Sphere, "Paper Ball 1", props, new Vector3(10.5f, 0.4f, 5.5f), Vector3.one * 0.8f, paper);
        Prim(PrimitiveType.Sphere, "Paper Ball 2", props, new Vector3(11.3f, 0.35f, 4.7f), Vector3.one * 0.7f, paper);
    }

    private static void BuildKeyboard(Transform parent, Vector3 center)
    {
        Material body = Mat("Keyboard", new Color(0.16f, 0.17f, 0.20f), 0.4f);
        Material key = Mat("Keycap", new Color(0.92f, 0.92f, 0.90f), 0.5f);
        Material accent = Mat("Keycap Accent", new Color(1f, 0.55f, 0.30f), 0.5f);

        Transform keyboard = Group("Keyboard", parent);
        keyboard.localPosition = center;

        Cube("Base", keyboard, new Vector3(0f, 0.275f, 0f), new Vector3(9.5f, 0.55f, 3.2f), body);

        const float pitch = 0.72f;
        const float keyY = 0.64f;
        for (int row = 1; row < 4; row++)
        {
            for (int col = 0; col < 12; col++)
            {
                bool isAccent = (row == 3 && col == 0) || (row == 2 && col == 11);
                Cube("Key", keyboard,
                    new Vector3((col - 5.5f) * pitch, keyY, (row - 1.5f) * pitch),
                    new Vector3(0.58f, 0.18f, 0.58f), isAccent ? accent : key, collider: false);
            }
        }

        // Bottom row with the space bar
        for (int col = 0; col < 3; col++)
        {
            Cube("Key", keyboard, new Vector3((col - 5.5f) * pitch, keyY, -1.5f * pitch), new Vector3(0.58f, 0.18f, 0.58f), key, collider: false);
            Cube("Key", keyboard, new Vector3((col + 3.5f) * pitch, keyY, -1.5f * pitch), new Vector3(0.58f, 0.18f, 0.58f), key, collider: false);
        }
        Cube("Space", keyboard, new Vector3(0f, keyY, -1.5f * pitch), new Vector3(3.5f, 0.18f, 0.58f), key, collider: false);
    }

    private static void BuildMonitor(Transform parent, Vector3 position)
    {
        Material black = Mat("Monitor", new Color(0.08f, 0.08f, 0.10f), 0.6f);
        Material screen = Mat("Monitor Screen", new Color(0.2f, 0.35f, 0.6f), 0.9f, new Color(0.25f, 0.5f, 0.95f) * 1.3f);

        Transform monitor = Group("Monitor", parent);
        monitor.localPosition = position;

        Cube("Stand Base", monitor, new Vector3(0f, 0.125f, -0.4f), new Vector3(4.5f, 0.25f, 2.6f), black);
        Cube("Stand Neck", monitor, new Vector3(0f, 2.4f, 0.3f), new Vector3(0.7f, 4.5f, 0.5f), black);
        Cube("Frame", monitor, new Vector3(0f, 7.2f, 0.7f), new Vector3(15f, 8.6f, 0.5f), black, collider: false);
        Cube("Screen", monitor, new Vector3(0f, 7.2f, 0.43f), new Vector3(14.2f, 7.8f, 0.05f), screen, collider: false);
    }

    private static void BuildMug(Transform parent, Vector3 position)
    {
        Material mugMat = Mat("Mug", new Color(0.85f, 0.25f, 0.25f), 0.75f);
        Material coffee = Mat("Coffee", new Color(0.22f, 0.12f, 0.05f), 0.9f);

        Transform mug = Group("Mug", parent);
        mug.localPosition = position;

        Prim(PrimitiveType.Cylinder, "Body", mug, new Vector3(0f, 1.5f, 0f), new Vector3(2.6f, 1.5f, 2.6f), mugMat);
        Prim(PrimitiveType.Cylinder, "Coffee", mug, new Vector3(0f, 2.98f, 0f), new Vector3(2.3f, 0.02f, 2.3f), coffee, collider: false);
        Cube("Handle", mug, new Vector3(1.75f, 1.5f, 0f), new Vector3(0.35f, 1.6f, 0.35f), mugMat);
        Cube("Handle Top", mug, new Vector3(1.5f, 2.3f, 0f), new Vector3(0.6f, 0.3f, 0.35f), mugMat);
        Cube("Handle Bottom", mug, new Vector3(1.5f, 0.7f, 0f), new Vector3(0.6f, 0.3f, 0.35f), mugMat);
    }

    private static void BuildPencilCup(Transform parent, Vector3 position)
    {
        Material cup = Mat("Pencil Cup", new Color(0.25f, 0.45f, 0.85f), 0.5f);
        Material inside = Mat("Dark", new Color(0.05f, 0.05f, 0.08f), 0.2f);
        Material pencil = Mat("Pencil", new Color(1f, 0.8f, 0.2f), 0.4f);
        Material eraser = Mat("Eraser Pink", new Color(1f, 0.6f, 0.7f), 0.2f);

        Transform group = Group("Pencil Cup", parent);
        group.localPosition = position;

        Prim(PrimitiveType.Cylinder, "Cup", group, new Vector3(0f, 1.3f, 0f), new Vector3(1.8f, 1.3f, 1.8f), cup);
        Prim(PrimitiveType.Cylinder, "Inside", group, new Vector3(0f, 2.59f, 0f), new Vector3(1.6f, 0.01f, 1.6f), inside, collider: false);

        Vector3[] tops =
        {
            new(-0.6f, 4.3f, 0.3f), new(0.5f, 4.5f, 0.5f), new(0.2f, 4.1f, -0.7f), new(-0.3f, 4.6f, -0.2f),
        };
        for (int i = 0; i < tops.Length; i++)
        {
            Vector3 bottom = new(tops[i].x * 0.3f, 1.2f, tops[i].z * 0.3f);
            GameObject p = Beam("Pencil", group, bottom, tops[i], 0.22f, pencil, collider: false);
            GameObject e = Prim(PrimitiveType.Cylinder, "Eraser", p.transform, new Vector3(0f, 1.02f, 0f), new Vector3(1.05f, 0.06f, 1.05f), eraser, collider: false);
            e.transform.localRotation = Quaternion.identity;
        }
    }

    private static void BuildLamp(Transform parent, Vector3 basePosition, Vector3 lookAt)
    {
        Material lampMat = Mat("Lamp", new Color(0.18f, 0.18f, 0.20f), 0.6f);
        Material bulb = Mat("Bulb", new Color(1f, 0.92f, 0.7f), 0.2f, new Color(1f, 0.85f, 0.55f) * 2f);

        Transform lamp = Group("Desk Lamp", parent);

        GameObject foot = Prim(PrimitiveType.Cylinder, "Base", lamp, basePosition + new Vector3(0f, 0.15f, 0f), new Vector3(2.2f, 0.15f, 2.2f), lampMat, collider: false);
        var box = foot.AddComponent<BoxCollider>();
        box.size = new Vector3(1.4f, 2f, 1.4f);

        Vector3 joint1 = basePosition + new Vector3(0f, 0.3f, 0f);
        Vector3 joint2 = basePosition + new Vector3(0f, 5.5f, 0.8f);
        Vector3 head = basePosition + new Vector3(1.9f, 6.4f, -1.8f);

        Beam("Arm 1", lamp, joint1, joint2, 0.25f, lampMat, collider: false);
        Prim(PrimitiveType.Sphere, "Joint", lamp, joint2, Vector3.one * 0.45f, lampMat, collider: false);
        Beam("Arm 2", lamp, joint2, head, 0.22f, lampMat, collider: false);

        Vector3 dir = (lookAt - head).normalized;
        GameObject shade = Prim(PrimitiveType.Cylinder, "Shade", lamp, head, new Vector3(1.6f, 0.4f, 1.6f), lampMat, collider: false);
        shade.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        Prim(PrimitiveType.Sphere, "Bulb", lamp, head + dir * 0.45f, Vector3.one * 0.7f, bulb, collider: false);

        var lightObject = new GameObject("Lamp Light");
        lightObject.transform.SetParent(lamp, false);
        lightObject.transform.SetPositionAndRotation(head + dir * 0.5f, Quaternion.LookRotation(dir));
        var spot = lightObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.85f, 0.6f);
        spot.intensity = 25f;
        spot.range = 20f;
        spot.spotAngle = 80f;
        spot.shadows = LightShadows.None;
    }

    // ------------------------------------------------------------------
    // Camera, light, systems, HUD
    // ------------------------------------------------------------------

    private static void SetupCameraAndLight(Camera camera, Light sun)
    {
        if (camera == null)
        {
            camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
        }

        camera.gameObject.tag = "MainCamera";
        camera.transform.position = new Vector3(0f, 19f, -17.5f);
        camera.transform.LookAt(new Vector3(0f, 0f, -0.5f));
        camera.fieldOfView = 33f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.14f, 0.19f);
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 200f;

        if (sun == null)
        {
            sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        sun.color = new Color(1f, 0.95f, 0.88f);
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.48f);
    }

    private static void BuildSystems(GameObject[] playerPrefabs, Transform map)
    {
        var systems = new GameObject(SystemsRootName);
        systems.AddComponent<NetworkObject>();
        var manager = systems.AddComponent<MiniGameManager>();
        var handler = systems.AddComponent<PostItGameHandler>();
        var setup = systems.AddComponent<PostItMiniGameSetUp>();

        Transform spawnRoot = Group("SpawnPoints", systems.transform);
        var spawnPoints = new Transform[SpawnPositions.Length];
        for (int i = 0; i < SpawnPositions.Length; i++)
        {
            Transform point = Group($"SpawnPoint_0{i + 1}", spawnRoot);
            point.position = SpawnPositions[i];
            Vector3 toCenter = -SpawnPositions[i];
            toCenter.y = 0f;
            point.rotation = Quaternion.LookRotation(toCenter.normalized);
            spawnPoints[i] = point;
        }

        Transform groundRoot = Group("Ground PostIts", map);

        var setupSO = new SerializedObject(setup);
        SerializedProperty spawnArray = setupSO.FindProperty("spawnPoints");
        spawnArray.arraySize = spawnPoints.Length;
        for (int i = 0; i < spawnPoints.Length; i++)
            spawnArray.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        setupSO.ApplyModifiedPropertiesWithoutUndo();

        var handlerSO = new SerializedObject(handler);
        handlerSO.FindProperty("groundVisualRoot").objectReferenceValue = groundRoot;
        handlerSO.ApplyModifiedPropertiesWithoutUndo();

        var managerSO = new SerializedObject(manager);
        managerSO.FindProperty("miniGameSetup").objectReferenceValue = setup;
        managerSO.FindProperty("miniGameHandler").objectReferenceValue = handler;
        for (int i = 0; i < 4; i++)
            managerSO.FindProperty($"character{i + 1}Prefab").objectReferenceValue = playerPrefabs[i];
        managerSO.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildHud()
    {
        var canvasObject = new GameObject(HudRootName);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Scoreboard background
        var panel = new GameObject("Score Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        var panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -24f);
        panelRect.sizeDelta = new Vector2(560f, 190f);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);

        TextMeshProUGUI score = Text("Score", panel.transform, new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(520f, 170f), 34f, TextAlignmentOptions.TopLeft);
        TextMeshProUGUI timer = Text("Timer", canvasObject.transform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(400f, 110f), 84f, TextAlignmentOptions.Top);
        TextMeshProUGUI center = Text("Center", canvasObject.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1200f, 600f), 56f, TextAlignmentOptions.Center);
        TextMeshProUGUI hint = Text("Hint", canvasObject.transform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1600f, 110f), 30f, TextAlignmentOptions.Bottom);
        hint.text = "WASD: move    <color=#FFE066>Q / E (alternate)</color>: shake off post-its\n" +
                    "Walk over dropped post-its to grab them (max 3), then bump into other slimes to stick them!";

        var hud = canvasObject.AddComponent<PostItHUD>();
        var hudSO = new SerializedObject(hud);
        hudSO.FindProperty("timerText").objectReferenceValue = timer;
        hudSO.FindProperty("centerText").objectReferenceValue = center;
        hudSO.FindProperty("scoreText").objectReferenceValue = score;
        hudSO.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.richText = true;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }

    private static void AddSceneToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == ScenePath)) return;

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material, float yaw = 0f, bool collider = true)
    {
        return Prim(PrimitiveType.Cube, name, parent, position, scale, material, yaw, collider);
    }

    private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, float yaw = 0f, bool collider = true)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>A cylinder going from one point to another (pencils, lamp arms...).</summary>
    private static GameObject Beam(string name, Transform parent, Vector3 from, Vector3 to, float thickness, Material material, bool collider)
    {
        Vector3 delta = to - from;
        GameObject go = Prim(PrimitiveType.Cylinder, name, parent, (from + to) * 0.5f,
            new Vector3(thickness, delta.magnitude * 0.5f, thickness), material, 0f, collider);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
        return go;
    }

    private static void Wall(Transform parent, Vector3 position, Vector3 size)
    {
        var go = new GameObject("Wall");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.AddComponent<BoxCollider>().size = size;
    }

    private static Material Mat(string name, Color color, float smoothness, Color? emission = null)
    {
        if (MaterialCache.TryGetValue(name, out Material cached))
            return cached;

        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);

        if (emission.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        else
        {
            material.DisableKeyword("_EMISSION");
        }

        EditorUtility.SetDirty(material);
        MaterialCache[name] = material;
        return material;
    }

    private static T FindRootComponent<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.TryGetComponent(out T component)) return component;
        return null;
    }

    private static List<T> FindRootComponents<T>(Scene scene) where T : Component
    {
        var result = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.TryGetComponent(out T component)) result.Add(component);
        return result;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
