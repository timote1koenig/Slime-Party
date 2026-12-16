using TMPro;
using UnityEngine;

/// <summary>
/// Local HUD of AngrySlime. Purely visual: it only reads the handler and my own SlimeBody.
/// Replaces the text parts of the old GameManager / MatchManager.
/// </summary>
public class AngrySlimeHud : MonoBehaviour
{
    public TMP_Text statusText;   // top left: my info
    public TMP_Text centerText;   // center: 3-2-1, CLEAR, results

    private void Update()
    {
        var handler = AngrySlimeGameHandler.Instance;
        if (handler == null || !handler.IsSpawned)
        {
            Set("", "");
            return;
        }

        SlimeBody me = SlimeBody.Local;

        switch (handler.CurrentPhase)
        {
            case AngrySlimeGameHandler.Phase.Waiting:
                Set("", "Waiting for players...");
                break;

            case AngrySlimeGameHandler.Phase.Countdown:
                float left = handler.TimeLeft;
                Set("", left > handler.CountdownTime ? "" : Mathf.CeilToInt(left).ToString());
                break;

            case AngrySlimeGameHandler.Phase.Playing:
                string status = me == null
                    ? $"Time {handler.TimeLeft:0}s"
                    : $"Score {me.Score.Value}\nSlimes {me.ShotsLeft}\nTime left {handler.TimeLeft:0}s";
                Set(status, me != null ? me.LocalMessage : "");
                break;

            case AngrySlimeGameHandler.Phase.Finished:
                Set("", handler.ResultsText);
                break;
        }
    }

    private void Set(string status, string center)
    {
        if (statusText != null) statusText.text = status;
        if (centerText != null) centerText.text = center;
    }
}