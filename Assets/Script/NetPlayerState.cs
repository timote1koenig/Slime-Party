using Unity.Netcode;
using UnityEngine;

public class NetPlayerState : NetworkBehaviour
{
    // 주인(Owner)만 쓰고, 모두가 읽을 수 있는 값들
    public NetworkVariable<int> Score = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> ShotsLeft = new(3,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<int> Result = new(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> FinishTime = new(0f,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    GameManager gm;

    public override void OnNetworkSpawn()
    {
        if (IsOwner) gm = FindFirstObjectByType<GameManager>();
    }

    void Update()
    {
        if (!IsOwner || gm == null) return;

        // 내 게임 상태를 내 점수판에 적기
        if (Score.Value != gm.Score) Score.Value = gm.Score;
        if (ShotsLeft.Value != gm.slime.ShotsLeft) ShotsLeft.Value = gm.slime.ShotsLeft;
        if (Result.Value != gm.ResultCode)
        {
            Result.Value = gm.ResultCode;
            FinishTime.Value = gm.Elapsed;
        }
    }
}