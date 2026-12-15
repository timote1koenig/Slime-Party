using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using TMPro;

public class GameManager : MonoBehaviour
{
    public SlimeSlingshot slime;
    public TMP_Text statusText;   // 왼쪽 위: 내 정보
    public TMP_Text centerText;   // 가운데: 3·2·1, CLEAR, 승패
    [Range(0f, 1f)] public float clearRatio = 0.7f;

    [Header("Score")]
    public int bonusPerSlime = 500;
    public int maxTimeBonus = 1000;
    public float timeBonusLimit = 60f;

    enum GameState { Playing, Clear, Fail }
    GameState state = GameState.Playing;

    KnockableBlock[] blocks;
    float elapsed;

    public int Score { get; private set; }
    public float Elapsed => elapsed;
    public int ResultCode => (int)state;     // 0 플레이중, 1 클리어, 2 실패
    public bool IsStarted { get; private set; }
    bool matchOver;

    bool IsOnline => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

    void Start()
    {
        blocks = FindObjectsByType<KnockableBlock>(FindObjectsSortMode.None);
        slime.CanShoot = false;   // 시작 전엔 발사 잠금
        statusText.text = "";
        centerText.text = "";
    }

    public void StartGame()
    {
        if (IsStarted) return;
        IsStarted = true;
        slime.CanShoot = true;
        centerText.text = "";
    }

    // 누가 이겼을 때 MatchManager가 부름
    public void EndMatch(string message)
    {
        matchOver = true;
        slime.CanShoot = false;
        centerText.text = message;
    }

    void Update()
    {
        if (!IsStarted) return;   // 시작 전엔 시간도 안 감
        if (matchOver) return;    // 누가 이겨서 끝났으면 멈춤

        if (state != GameState.Playing)
        {
            // 혼자 할 때만 Enter 재시작
            var kb = Keyboard.current;
            if (!IsOnline && kb != null &&
                (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        elapsed += Time.deltaTime;

        int knocked = 0;
        int blockScore = 0;
        foreach (var b in blocks)
        {
            if (b.IsKnocked)
            {
                knocked++;
                blockScore += b.points;
            }
        }
        Score = blockScore;

        if (knocked >= Mathf.CeilToInt(blocks.Length * clearRatio))
        {
            OnClear(blockScore);
            return;
        }

        if (slime.CurrentState == SlimeSlingshot.State.Done)
        {
            OnFail();
            return;
        }

        UpdateHud();
    }

    void UpdateHud()
    {
        statusText.text = $"Score {Score}\nSlimes {slime.ShotsLeft}\nTime {elapsed:0.0}s";
    }

    string EndHint => IsOnline ? "Waiting for others..." : "Press Enter to restart";

    void OnClear(int blockScore)
    {
        state = GameState.Clear;
        slime.CanShoot = false;

        int slimeBonus = slime.ShotsLeft * bonusPerSlime;
        int timeBonus = Mathf.RoundToInt(maxTimeBonus * Mathf.Clamp01(1f - elapsed / timeBonusLimit));
        Score = blockScore + slimeBonus + timeBonus;

        UpdateHud();
        centerText.text =
            $"CLEAR!\n<size=35%>Blocks {blockScore} + Slimes {slimeBonus} + Time {timeBonus}\n" +
            $"Score {Score}\n{EndHint}</size>";
    }

    void OnFail()
    {
        state = GameState.Fail;
        UpdateHud();
        centerText.text = $"FINISH!\n<size=35%>Score {Score}\n{EndHint}</size>";
    }
}