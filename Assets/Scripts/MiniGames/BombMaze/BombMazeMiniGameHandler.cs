using UnityEngine;

[RequireComponent(typeof(MazeBuilder))]
public class BombMazeMiniGameHandler : MonoBehaviour, IMiniGameHandler
{
    private MazeBuilder mazeBuilder;

    private bool isReady = false;

    private void Start()
    {
        mazeBuilder = GetComponent<MazeBuilder>();
    }

    public void Update()
    {
        if (!isReady)
            return;
    }

    public void StartMiniGame()
    {
        isReady = true;
        mazeBuilder.GoToPlayerAnimation();
    }
}
