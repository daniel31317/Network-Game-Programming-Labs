using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;


public class NetworkGameManager : MonoBehaviour
{
    private string sessionId;
    public static NetworkGameManager instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }

        sessionId = Guid.NewGuid().ToString();

        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        //this is so the players session id is unique to them and even if the close the game they wil lstill ahve the same id and be able to rejoin

        /* Add back in before exe
        if (PlayerPrefs.HasKey("SavedSessionID"))
        {
            sessionId = PlayerPrefs.GetString("SavedSessionID");
            Debug.Log("Welcome back! Loaded existing ID: " + sessionId);
        }
        else
        {
            sessionId = Guid.NewGuid().ToString();
            PlayerPrefs.SetString("SavedSessionID", sessionId);
            PlayerPrefs.Save();
            Debug.Log("First time launch! Generated new ID: " + sessionId);
        }*/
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
            SceneManager.LoadScene("MainMenu");
            Destroy(gameObject);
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
