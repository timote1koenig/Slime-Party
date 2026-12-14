using System;
using UnityEngine;

public class LeaderboardScoreDisplayer : MonoBehaviour
{
    [SerializeField] private TMPro.TextMeshProUGUI player1ScoreText;
    [SerializeField] private TMPro.TextMeshProUGUI player2ScoreText;
    [SerializeField] private TMPro.TextMeshProUGUI player3ScoreText;
    [SerializeField] private TMPro.TextMeshProUGUI player4ScoreText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        player1ScoreText.text = $"Player 1 Score: {PlayerManager.Instance.GetScorePlayer1()}";
        player2ScoreText.text = $"Player 2 Score: {PlayerManager.Instance.GetScorePlayer2()}";
        player3ScoreText.text = $"Player 3 Score: {PlayerManager.Instance.GetScorePlayer3()}";
        player4ScoreText.text = $"Player 4 Score: {PlayerManager.Instance.GetScorePlayer4()}";
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
