using Assets.Scripts;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;


public class NetworkGameManager : MonoBehaviour
{

    public enum GameState
    {
        MAINMENU,
        LOBBY,
        INGAME
    }

    private static readonly Vector3[] spawnLocations = new Vector3[]
    {
        new Vector3(-6, 0, 0),
        new Vector3(-2, 0, 0),
        new Vector3(2, 0, 0),
        new Vector3(6, 0, 0)
    };

    private static readonly Color32[] playerColours = new Color32[]
{
        new Color32(255, 255, 255, 255), //White
        new Color32(255, 0, 0, 255),     //Red
        new Color32(0, 255, 0, 255),     //Green
        new Color32(0, 0, 255, 255)      //Blue
};


    private string sessionId;

    private bool roundStarted = false;
    public bool RoundStarted => roundStarted;
    public static NetworkGameManager instance;

    public GameState gameState;

    private void Awake()
    {
        gameState = GameState.MAINMENU;

        if (instance == null)
        {
            instance = this;
        }

        sessionId = Guid.NewGuid().ToString();

        DontDestroyOnLoad(gameObject);
    }


    [SerializeField] private TMP_InputField playerNameInput;

    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private float enemyRespawnDelay = 3f;

    private Dictionary<ulong, PlayerData> connectedPlayers =
            new Dictionary<ulong, PlayerData>();

    private Dictionary<string, PlayerData> savedSessions =
            new Dictionary<string, PlayerData>();

    private string playerName;

    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        menuCanvas.gameObject.SetActive(false);
        savedSessions.Clear();

        AssignInitialPlayerName();

        gameState = GameState.LOBBY;

        NetworkManager.Singleton.SceneManager.LoadScene(
                "Lobby",
                UnityEngine.SceneManagement.LoadSceneMode.Single
            );
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        menuCanvas.gameObject.SetActive(false);

        AssignInitialPlayerName();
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

        PlayerData newPlayer = new PlayerData();
        newPlayer.PlayerName = $"Player {clientId}";
        newPlayer.Score = 0;
        newPlayer.Kills = 0;
        newPlayer.Deaths = 0;
        int spawnIndex = (int)clientId % 4;
        newPlayer.spawnLocation = spawnLocations[spawnIndex];
        newPlayer.colour = playerColours[spawnIndex];

        if(connectedPlayers.TryAdd(clientId, newPlayer))
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                PlayerNetworkData networkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();

                if (networkData != null)
                {
                    networkData.SetSpawnPositionAndTeleport(newPlayer.spawnLocation);
                    networkData.SetAssignedColour(newPlayer.colour);
                }

            }
        }
        else
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                PlayerNetworkData networkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();
                
                if (networkData != null)
                {
                    if (connectedPlayers.TryGetValue(clientId, out PlayerData oldPlayer))
                    {
                        networkData.SetSpawnPositionAndTeleport(oldPlayer.spawnLocation);
                        networkData.SetAssignedColour(oldPlayer.colour);
                    }       
                }

            }
        }

        if (roundStarted)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(
            clientId, out NetworkClient client))
            {
                if (client.PlayerObject != null)
                {
                    PlayerNetworkData networkData =
                    client.PlayerObject.GetComponent<PlayerNetworkData>();
                    if (networkData != null)
                    {
                        networkData.SetPlaying();
                    }
                        
                }
            }
        }

        PlayerData player = connectedPlayers[clientId];
        Debug.Log($"Player {player.PlayerName} registered. " +
        $"Total players: {connectedPlayers.Count}");
    }


    private void HandleClientDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
            if (!string.IsNullOrEmpty(player.SessionId))
            {
                savedSessions[player.SessionId] = player;
                Debug.Log($"Saved session for {player.PlayerName}, " +
                $"Score: {player.Score}");
            }

            connectedPlayers.Remove(clientId);
            Debug.Log($"Player {player.PlayerName} disconnected. " +
            $"Connected players: {connectedPlayers.Count}");
        }
    }


    public void UpdatePlayerRecord(ulong clientId, string playerName, int score)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (!connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
            player = new PlayerData();
            StartCoroutine(WaitForPlayerNetworkData(player, clientId));
            connectedPlayers.Add(clientId, player);
        }
        player.PlayerName = playerName;
        player.Score = score;

        Debug.Log($"Updated player {clientId}: " +
        $"{player.PlayerName}, Score: {player.Score}");
    }



    private IEnumerator WaitForPlayerNetworkData(PlayerData player, ulong clientId)
    {
        int spawnIndex = (int)clientId % 4;
        player.spawnLocation = spawnLocations[spawnIndex];
        player.colour = playerColours[spawnIndex];

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            //safety check to avoid infinite loop if PlayerNetworkData is not found and is safer than while(true)
            int count = 0;

            while(count < 100)
            {
                PlayerNetworkData networkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();
                if (networkData == null)
                {
                    count++;
                    yield return null;
                    continue;

                }
                    
                

                if (networkData.IsHost)
                {
                    //break out of loop
                    count = int.MaxValue;
                    networkData.SetSpawnPositionAndTeleport(player.spawnLocation);
                    networkData.SetAssignedColour(player.colour);
                }
                yield return null;
            }
        }
    }

    public bool TryGetSavedSession(string sessionId, out PlayerData player)
    {
        return savedSessions.TryGetValue(sessionId, out player);
    }

    public void RegisterPlayerSession(ulong clientId, string sessionId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (!connectedPlayers.TryGetValue(clientId, out PlayerData player))
        {
            player = new PlayerData();
            connectedPlayers.Add(clientId, player);
        }

        player.SessionId = sessionId;

        if (savedSessions.TryGetValue(sessionId, out PlayerData savedPlayer))
        {
            player.PlayerName = savedPlayer.PlayerName;
            player.Score = savedPlayer.Score;
            player.Kills = savedPlayer.Kills;
            player.Deaths = savedPlayer.Deaths;
            player.spawnLocation = savedPlayer.spawnLocation;
            player.colour = savedPlayer.colour;
            Debug.Log($"Found returning player: {player.PlayerName}, " +
            $"Saved Score: {player.Score}");
        }
        else
        {
            Debug.Log($"New player session registered: {sessionId}");
        }


        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            PlayerNetworkData networkData = client.PlayerObject?.GetComponent<PlayerNetworkData>();
            if (networkData != null)
                networkData.RestorePlayerData(player);
        }
    }

    public void CheckAllPlayersReady()
    {
        if (!NetworkManager.Singleton.IsServer || roundStarted)
            return;
        if (NetworkManager.Singleton.ConnectedClients.Count < 2)
            return;
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                return;
            PlayerNetworkData player =
            client.PlayerObject.GetComponent<PlayerNetworkData>();
            if (player == null || !player.IsReady.Value)
                return;
        }
        roundStarted = true;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
             
            if (client.PlayerObject == null) continue;
            PlayerNetworkData player =
            client.PlayerObject.GetComponent<PlayerNetworkData>();
            if (player != null)
            {
                player.SetPlaying();
            }
        }

        Debug.Log("All players ready! Round starting...");
        SpawnEnemy();

    }



    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            menuCanvas.gameObject.SetActive(true);
        }
    }
    public string GetPlayerName()
    {
        return playerName;
    }

    public string GetSessionId()
    {
        return sessionId;
    }

    public void SetGameState(GameState gs)
    {
        gameState = gs;
    }

    private void SpawnEnemy()
    {
        if (!NetworkManager.Singleton.IsServer)
            return;
        Vector3 spawnPoint = GetRandomSpawnPoint();
        GameObject enemy = Instantiate(
        enemyPrefab, spawnPoint, Quaternion.identity);
        enemy.GetComponent<NetworkObject>().Spawn();
    }

    private Vector3 GetRandomSpawnPoint()
    {
        Vector3 val = new Vector3();

        val.x = UnityEngine.Random.Range(-8.5f, 8.5f);
        val.y = UnityEngine.Random.Range(-3.5f, 3.5f);
        val.z = 0;

        return val;
    }

    public void ScheduleEnemyRespawn()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        StartCoroutine(RespawnEnemyAfterDelay());
    }
    private IEnumerator RespawnEnemyAfterDelay()
    {
        yield return new WaitForSeconds(enemyRespawnDelay);
        if (!NetworkManager.Singleton.IsServer)
            yield break;
        SpawnEnemy();
    }

    private void AssignInitialPlayerName()
    {
        playerName = playerNameInput.text;
        if (string.IsNullOrWhiteSpace(playerName))
            playerName = $"Player {NetworkManager.Singleton.LocalClientId}";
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
