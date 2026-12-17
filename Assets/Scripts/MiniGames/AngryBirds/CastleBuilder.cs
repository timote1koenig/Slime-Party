using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class CastleBuilder : MonoBehaviour
{
    public GameObject woodPrefab;
    public GameObject stonePrefab;

    [Header("성벽 (앞)")]
    public int wallWidth = 7;
    public int wallHeight = 3;
    public int wallStoneRows = 1;     // 아래 몇 줄을 돌로

    [Header("모서리 탑 (양쪽)")]
    public int towerSize = 2;
    public int towerHeight = 5;
    public int towerStoneRows = 2;

    [Header("본성 (가운데 뒤)")]
    public bool buildKeep = true;
    public int keepSize = 3;
    public int keepHeight = 5;
    public int keepStoneRows = 2;
    public float keepDistance = 4f;   // 성벽 뒤로 거리

    public float gap = 0.01f;         // 블록 사이 살짝 띄우기 (겹침 방지)

    [ContextMenu("Build Castle")]
    void Build()
    {
        Clear();

        float wallLeft = -(wallWidth - 1) / 2f;
        float wallRight = (wallWidth - 1) / 2f;

        // 성벽
        for (int x = 0; x < wallWidth; x++)
        {
            for (int y = 0; y < wallHeight; y++)
                Place(y < wallStoneRows, wallLeft + x, y, 0);

            if (x % 2 == 0) Place(false, wallLeft + x, wallHeight, 0);   // 톱니
        }

        // 양쪽 탑
        BuildTower(wallLeft - towerSize);
        BuildTower(wallRight + 1);

        // 본성 (속 빈 탑)
        if (buildKeep)
        {
            float keepLeft = -(keepSize - 1) / 2f;
            for (int i = 0; i < keepSize; i++)
            {
                for (int j = 0; j < keepSize; j++)
                {
                    bool edge = i == 0 || j == 0 || i == keepSize - 1 || j == keepSize - 1;
                    if (!edge) continue;

                    for (int y = 0; y < keepHeight; y++)
                        Place(y < keepStoneRows, keepLeft + i, y, keepDistance + j);

                    if ((i + j) % 2 == 0) Place(false, keepLeft + i, keepHeight, keepDistance + j);
                }
            }
        }
    }

    void BuildTower(float startX)
    {
        for (int i = 0; i < towerSize; i++)
        {
            for (int j = 0; j < towerSize; j++)
            {
                for (int y = 0; y < towerHeight; y++)
                    Place(y < towerStoneRows, startX + i, y, j);

                if ((i + j) % 2 == 0) Place(false, startX + i, towerHeight, j);   // 톱니
            }
        }
    }

    void Place(bool stone, float x, float y, float z)
    {
        GameObject prefab = stone ? stonePrefab : woodPrefab;
        GameObject go;
#if UNITY_EDITOR
        go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, transform);
        Undo.RegisterCreatedObjectUndo(go, "Build Castle");
#else
        go = Instantiate(prefab, transform);
#endif
        go.transform.localPosition = new Vector3(x, 0.5f + y * (1f + gap), z);
        go.transform.localRotation = Quaternion.identity;
    }

    [ContextMenu("Clear Castle")]
    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
#if UNITY_EDITOR
            Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
#else
            Destroy(transform.GetChild(i).gameObject);
#endif
        }
    }
}