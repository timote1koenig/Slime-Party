using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>Timer, countdown, scoreboard and results of the post-it game.</summary>
public class PostItHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text centerText;
    [SerializeField] private TMP_Text scoreText;

    private readonly List<PostItBody> sorted = new();
    private readonly StringBuilder builder = new();

    private void Update()
    {
        PostItGameHandler handler = PostItGameHandler.Instance;

        if (handler == null || !handler.IsSpawned)
        {
            Set(timerText, "");
            Set(centerText, "Waiting for players...");
            Set(scoreText, "");
            return;
        }

        float timeLeft = handler.TimeLeft;

        switch (handler.CurrentPhase)
        {
            case PostItGameHandler.Phase.Waiting:
                Set(timerText, "");
                Set(centerText, "Waiting for players...");
                break;

            case PostItGameHandler.Phase.Countdown:
                Set(timerText, "");
                Set(centerText, timeLeft > handler.CountdownTime
                    ? "GET READY!"
                    : $"<size=200%>{Mathf.CeilToInt(timeLeft)}</size>");
                break;

            case PostItGameHandler.Phase.Playing:
                int seconds = Mathf.CeilToInt(timeLeft);
                Set(timerText, seconds <= 10 ? $"<color=#FF5A5A>{seconds}</color>" : seconds.ToString());
                Set(centerText, handler.RoundTime - timeLeft < 1.2f ? "<size=200%>SHAKE IT!</size>" : "");
                break;

            case PostItGameHandler.Phase.Finished:
                Set(timerText, "");
                Set(centerText, handler.ResultsText);
                break;
        }

        UpdateScoreboard(handler);
    }

    private void UpdateScoreboard(PostItGameHandler handler)
    {
        sorted.Clear();
        foreach (PostItBody body in PostItBody.All)
            if (body != null && body.IsSpawned) sorted.Add(body);
        sorted.Sort((a, b) => a.PlayerIndex.CompareTo(b.PlayerIndex));

        builder.Clear();
        foreach (PostItBody body in sorted)
        {
            string hex = PostItVisuals.Hex(PostItVisuals.PlayerColor(body.PlayerIndex));
            builder.Append($"<color=#{hex}>P{body.PlayerIndex + 1}</color>");
            if (body.IsOwner) builder.Append(" (YOU)");
            builder.Append($"   {body.NoteCount} post-its");
            if (body.Carried > 0) builder.Append($"   <color=#FFE066>holding {body.Carried}/{handler.MaxCarry}</color>");
            builder.Append('\n');
        }

        Set(scoreText, builder.ToString());
    }

    private static void Set(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
            text.text = value;
    }
}
