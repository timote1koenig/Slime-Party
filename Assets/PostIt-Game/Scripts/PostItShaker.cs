using UnityEngine;
using System.Collections.Generic;

public class PostItShaker : MonoBehaviour
{
    [Header("입력 (나중에 팀 입력 방식으로 교체)")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;

    [Header("밸런스")]
    public int shakesPerPostIt = 6;   // 몇 번 흔들어야 1장 떨어지는지
    public float shakeAngle = 15f;    // 흔들 때 기울어지는 각도

    public List<Transform> postIts = new List<Transform>();

    KeyCode lastKey = KeyCode.None;
    int shakeCount = 0;
    float targetTilt = 0f;

    void Start()
    {
        // 자식 중 이름이 "PostIt"으로 시작하는 걸 자동 등록
        foreach (Transform child in transform)
            if (child.name.StartsWith("PostIt")) postIts.Add(child);
    }

    void Update()
    {
        if (Input.GetKeyDown(leftKey)) TryShake(leftKey, -1);
        if (Input.GetKeyDown(rightKey)) TryShake(rightKey, 1);

        // 흔들림 연출: 목표 각도로 기울었다가 서서히 복귀
        targetTilt = Mathf.Lerp(targetTilt, 0f, Time.deltaTime * 8f);
        transform.rotation = Quaternion.Euler(0, 0, targetTilt);
    }

    void TryShake(KeyCode key, int dir)
    {
        if (key == lastKey) return;   // 같은 키 연타는 무효 → 번갈아 눌러야 함
        lastKey = key;

        targetTilt = shakeAngle * dir;
        shakeCount++;

        if (shakeCount >= shakesPerPostIt && postIts.Count > 0)
        {
            shakeCount = 0;
            DropRandomPostIt();
        }
    }

    void DropRandomPostIt()
    {
        int i = Random.Range(0, postIts.Count);
        Transform p = postIts[i];
        postIts.RemoveAt(i);

        p.SetParent(null);   // 몸에서 분리
        Rigidbody rb = p.gameObject.AddComponent<Rigidbody>();
        rb.AddForce(Random.insideUnitSphere * 2f + Vector3.up * 2f, ForceMode.Impulse);

        Debug.Log($"포스트잇 떨어짐! 남은 개수: {postIts.Count}");
    }
}
