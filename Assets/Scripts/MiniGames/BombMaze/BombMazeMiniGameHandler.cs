using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class BombMazeMiniGameHandler : MonoBehaviour, IMiniGameHandler
{
    [SerializeField] private float passDistance = 2.5f;

    private const ulong NoCarrier = ulong.MaxValue;

    private BombBehavior bomb;
    private MiniGameManager miniGameManager;
    private ulong carrierClientId = NoCarrier;
    private bool isReady;
    private bool bombAttached;

    private void Awake()
    {
        bomb = FindAnyObjectByType<BombBehavior>();
        miniGameManager = FindAnyObjectByType<MiniGameManager>();
    }

    private void Update()
    {
        if (!isReady)
            return;

        if (!bombAttached)
            TryAttachBombToCarrier();

        if (NetworkManager.Singleton == null ||
            NetworkManager.Singleton.LocalClientId != carrierClientId ||
            Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        if (miniGameManager == null)
        {
            Debug.LogError("BombMazeMiniGameHandler: MiniGameManager is missing.");
            return;
        }

        miniGameManager.RequestBombPass();
    }

    public void StartMiniGame()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
            return;

        if (bomb == null)
            bomb = FindAnyObjectByType<BombBehavior>();
        if (miniGameManager == null)
            miniGameManager = FindAnyObjectByType<MiniGameManager>();

        if (bomb == null)
        {
            Debug.LogError("BombMazeMiniGameHandler: BombBehavior was not found in the scene.");
            return;
        }

        if (miniGameManager == null)
        {
            Debug.LogError("BombMazeMiniGameHandler: MiniGameManager was not found in the scene.");
            return;
        }

        List<PlayerMovement> players = new();
        foreach (PlayerMovement player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (player.IsSpawned)
                players.Add(player);
        }

        if (players.Count == 0)
        {
            Debug.LogError("BombMazeMiniGameHandler: No spawned players are available to carry the bomb.");
            return;
        }

        carrierClientId = players[Random.Range(0, players.Count)].OwnerClientId;
        isReady = true;
        miniGameManager.SetBombCarrierClientRpc(carrierClientId);
        StartCoroutine(ExplodeAfter(bomb.GetRandomExplosionDelay()));

        Debug.Log($"BombMazeMiniGameHandler: Press E near another player to pass the bomb. First carrier: {carrierClientId}.");
    }

    public void SetBombCarrier(ulong clientId)
    {
        carrierClientId = clientId;
        isReady = true;
        bombAttached = false;
        TryAttachBombToCarrier();
    }

    public void TryPassBomb(ulong senderClientId)
    {
        if (!NetworkManager.Singleton.IsServer || !isReady || senderClientId != carrierClientId)
            return;

        PlayerMovement carrier = FindPlayer(senderClientId);
        if (carrier == null)
            return;

        PlayerMovement closestPlayer = null;
        float closestDistanceSquared = passDistance * passDistance;

        foreach (PlayerMovement player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (!player.IsSpawned || player.OwnerClientId == senderClientId)
                continue;

            float distanceSquared = (player.transform.position - carrier.transform.position).sqrMagnitude;
            if (distanceSquared < closestDistanceSquared)
            {
                closestDistanceSquared = distanceSquared;
                closestPlayer = player;
            }
        }

        if (closestPlayer != null)
            miniGameManager.SetBombCarrierClientRpc(closestPlayer.OwnerClientId);
    }

    public void HandleBombExploded(ulong loserClientId, Vector3 explosionPosition)
    {
        isReady = false;

        PlayerMovement loser = FindPlayer(loserClientId);
        if (loser == null)
        {
            Debug.LogError($"BombMazeMiniGameHandler: Player {loserClientId} could not be found at explosion time.");
        }
        else
        {
            loser.Die();
            Debug.LogWarning($"BombMazeMiniGameHandler: Player {loserClientId} lost the round when the bomb exploded.");
        }

        if (bomb == null)
            bomb = FindAnyObjectByType<BombBehavior>();

        if (bomb != null)
        {
            bomb.transform.position = explosionPosition;
            bomb.Explode();
        }
        else
        {
            Debug.LogError("BombMazeMiniGameHandler: BombBehavior was missing when the bomb exploded.");
        }
    }

    private IEnumerator ExplodeAfter(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (!NetworkManager.Singleton.IsServer || !isReady)
            yield break;

        miniGameManager.BombExplodedClientRpc(carrierClientId, bomb.transform.position);
        isReady = false;
    }

    private void TryAttachBombToCarrier()
    {
        if (bomb == null)
            bomb = FindAnyObjectByType<BombBehavior>();

        PlayerMovement carrier = FindPlayer(carrierClientId);
        if (bomb == null || carrier == null)
            return;

        bomb.AttachTo(carrier.transform);
        bombAttached = true;
    }

    private static PlayerMovement FindPlayer(ulong clientId)
    {
        foreach (PlayerMovement player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (player.IsSpawned && player.OwnerClientId == clientId)
                return player;
        }

        return null;
    }
}
