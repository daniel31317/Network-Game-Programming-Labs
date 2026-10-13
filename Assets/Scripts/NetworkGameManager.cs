using UnityEngine;
using Unity.Netcode;
using TMPro;
using UnityEngine.InputSystem;

public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;

    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private Canvas inGameCanvas;
    
    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }


    private void Start()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
    }
    private void OnEnable()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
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
        Debug.Log($"Player connected: {clientId}");
    }
    private void HandleClientDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        menuCanvas.gameObject.SetActive(true);
        inGameCanvas.gameObject.SetActive(false);
        Debug.Log($"Player disconnected: {clientId}");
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
