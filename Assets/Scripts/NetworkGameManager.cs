using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;


public class NetworkGameManager : MonoBehaviour
{

    public enum GameState
    {
        MAINMENU,
        LOBBY,
        INGAME
    }

    private string sessionId;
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

    private FixedString64Bytes playerName;

    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        menuCanvas.gameObject.SetActive(false);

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
    }


    private void HandleClientDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
    }

    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            menuCanvas.gameObject.SetActive(true);
        }
    }


    public FixedString64Bytes GetPlayerName()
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

    public void AssignInitialPlayerName()
    {
        string value = playerNameInput.text.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {NetworkManager.Singleton.LocalClientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        if (string.IsNullOrWhiteSpace(value))
            value = $"Player {NetworkManager.Singleton.LocalClientId}";


        playerName = value;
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
