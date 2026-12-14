using UnityEngine;

public class SnowBallGameHandler : MonoBehaviour, IMiniGameHandler
{
    private bool isReady = false;

    private void Start()
    {
    }

    public void Update()
    {
        if (!isReady)
            return;
    }

    public void StartMiniGame()
    {
        isReady = true;
    }
}

