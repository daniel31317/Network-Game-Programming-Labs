using Assets.Scripts;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;


public class NetworkGameManager : MonoBehaviour
{
    public static NetworkGameManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }


    [SerializeField] private TMP_InputField playerNameInput;

    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private Canvas inGameCanvas;

    private Dictionary<ulong, PlayerData> connectedPlayers =
            new Dictionary<ulong, PlayerData>();

    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }


    private void OnDisable()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);

        PlayerData newPlayer = new PlayerData();
        newPlayer.PlayerName = $"Player {clientId}";
        newPlayer.Score = 0;
        newPlayer.Kills = 0;
        newPlayer.Deaths = 0;

        connectedPlayers.TryAdd(clientId, newPlayer);

        PlayerData player = connectedPlayers[clientId];
        Debug.Log($"Player {player.PlayerName} registered. " +
        $"Total players: {connectedPlayers.Count}");
    }
    private void HandleClientDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        menuCanvas.gameObject.SetActive(true);
        inGameCanvas.gameObject.SetActive(false);

        if (connectedPlayers.Remove(clientId))
            Debug.Log($"Player {clientId} removed. " +
            $"Connected: {connectedPlayers.Count}");
    }


    public void UpdatePlayerRecord(ulong clientId, string playerName, int score)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (!connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
            player = new PlayerData();
            connectedPlayers.Add(clientId, player);
        }
        player.PlayerName = playerName;
        player.Score = score;
        Debug.Log($"Updated player {clientId}: " +
        $"{player.PlayerName}, Score: {player.Score}");
    }

    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            menuCanvas.gameObject.SetActive(true);
            inGameCanvas.gameObject.SetActive(false);
        }
    }
    public string GetPlayerName()
    {
        return playerNameInput.text;
    }


    private void Update()
    {
        if (Keyboard.current != null 
            && Keyboard.current.escapeKey.wasPressedThisFrame 
            && NetworkManager.Singleton != null 
            && NetworkManager.Singleton.IsClient 
            && !NetworkManager.Singleton.IsHost) 
        { 
            NetworkManager.Singleton.Shutdown(); 
        }
    }
}
