using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Definitions;

public class NetworkGameManager : MonoBehaviour
{
    public static NetworkGameManager instance;

    private Task initialiseAsyncTask;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this; 
            sessionId = Guid.NewGuid().ToString();
            initialiseAsyncTask = InitialiseAsync();
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if(creatingScreen != null)
        {
            creatingScreen.SetActive(false);
        }

        if (joiningScreen != null)
        {
            joiningScreen.SetActive(false);
        }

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
    private TMP_InputField playerNameInput;
    private TMP_InputField lobbyCodeInput;
    private TMP_InputField lobbyNameInput;
    private Toggle privateLobbyToggle;

    private string sessionId;

    private GameObject joiningScreen;
    private GameObject creatingScreen;

    private FixedString64Bytes playerName;

    private bool connectedToServer = false;

    private string lobbyCode;
    private string lobbyName;
    private ISession currentSession;

    private struct ConnectedPlayersInfo
    {
        public ConnectedPlayersInfo(ulong clientid, string sessionid)
        {
            ClientId = clientid;
            SessionId = sessionid;
        }

        public ulong ClientId;
        public string SessionId;
    }


    private struct BannedPlayersInfo
    {
        public BannedPlayersInfo(string clientName, string sessionid)
        {
            ClientName = clientName;
            SessionId = sessionid;
        }

        public string ClientName;
        public string SessionId;
    }

    private List<ConnectedPlayersInfo> connectedPlayerInfo = new List<ConnectedPlayersInfo>();
    private List<BannedPlayersInfo> bannedPlayerInfo = new List<BannedPlayersInfo>();


    public async void StartHostAsync()
    {
        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

        //https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.4/manual/basics/connection-approval.html
        NetworkManager.Singleton.ConnectionApprovalCallback = null;
        NetworkManager.Singleton.ConnectionApprovalCallback += ApprovalCheck;

        AssignInitialPlayerName();

        lobbyName = lobbyNameInput.text;

        bool createLobbyNameLater = false;

        if (string.IsNullOrEmpty(lobbyName))
        {
            FixedString64Bytes playerName = GetPlayerName();
            if (!string.IsNullOrEmpty(playerName.ToString()))
            {
                lobbyName = playerName + "'s Lobby";
            }
            else
            {
                lobbyName = "New Lobby";
                createLobbyNameLater = true;

            }
        }

        creatingScreen.SetActive(true);

        try
        {
            //make sure the task login form eariler happens
            await initialiseAsyncTask;

            bool privateLobby = privateLobbyToggle.isOn;

            SessionOptions options = new SessionOptions { MaxPlayers = 8, Name = lobbyName, IsPrivate = privateLobby }.WithRelayNetwork();

            currentSession = await MultiplayerService.Instance.CreateSessionAsync(options);

            //get lobby code so it can be shown
            lobbyCode = currentSession.Code;

            if (createLobbyNameLater)
            {
                lobbyName = "Lobby " + lobbyCode;
                currentSession.AsHost().Name = lobbyName;
                await currentSession.AsHost().SavePropertiesAsync();
            }

            await VoiceChatManager.instance.LoginToVivoxAsync();

            //join channel
            VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.None);


            NetworkManager.Singleton.SceneManager.LoadScene(
                    "Lobby",
                    UnityEngine.SceneManagement.LoadSceneMode.Single
                );
        }
        catch(Exception e)
        {
            creatingScreen.SetActive(false);
            Debug.Log(e);

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;

            await LeaveSessionAsync(false);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }
    }




    public async void StartClientAsync()
    {
        if (NetworkManager.Singleton.IsListening)
        {
            return;
        }

        if (string.IsNullOrEmpty(lobbyCodeInput.text))
            return;

        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

        byte[] sessionIdPayload = Encoding.UTF8.GetBytes(sessionId);
        NetworkManager.Singleton.NetworkConfig.ConnectionData = sessionIdPayload;

        AssignInitialPlayerName();

        joiningScreen.SetActive(true);

        try
        {
            //make sure logged in
            await initialiseAsyncTask;

            currentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(lobbyCodeInput.text.Trim());

            //lobby code for showing in next scene
            lobbyCode = currentSession.Code;

            await VoiceChatManager.instance.LoginToVivoxAsync();

            VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.None);
        }
        catch(Exception e)
        {
            joiningScreen.SetActive(false);

            Debug.Log(e);

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;

            await LeaveSessionAsync(false);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

    }

    public async void StartClientFromServerBrowserAsync(string serverBrowserSessionId)
    {
        if (NetworkManager.Singleton.IsListening)
        {
            return;
        }

        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

        byte[] sessionIdPayload = Encoding.UTF8.GetBytes(sessionId);
        NetworkManager.Singleton.NetworkConfig.ConnectionData = sessionIdPayload;

        AssignInitialPlayerName();

        joiningScreen.SetActive(true);


        try
        {
            currentSession = await MultiplayerService.Instance.JoinSessionByIdAsync(serverBrowserSessionId);

            lobbyCode = currentSession.Code;

            await VoiceChatManager.instance.LoginToVivoxAsync();

            VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.None);
        }
        catch (Exception e)
        {

            joiningScreen.SetActive(false);

            Debug.Log(e);

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;

            await LeaveSessionAsync(false);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }

    }


    private async Task InitialiseAsync()
    {
        //await unity services and sign in
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }



    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        NetworkManager.Singleton.ConnectionApprovalCallback -= ApprovalCheck;
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) 
            return;
    }


    private void HandleClientDisconnected(ulong clientId)
    {
        if (NetworkManager.Singleton.IsServer)
            return;

        VoiceChatManager.instance.DisconnectFromVoiceChatSafe();
    }



    public async void StopConnection()
    {
        if (NetworkManager.Singleton == null) 
            return;

        connectedToServer = false;

        //if server disconnects clear clients and the relevant info
        if (NetworkManager.Singleton.IsServer)
        {
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                //dont disconnect host just yet
                if (clientId == NetworkManager.Singleton.LocalClientId)
                    continue;

                NetworkManager.Singleton.DisconnectClient(clientId);
            }

            bannedPlayerInfo.Clear();
            connectedPlayerInfo.Clear();

        } //if its player disconnecting from game scene handle it
        else if (SceneManager.GetActiveScene().name == "Game")
        {
            if (NetworkManager.Singleton.IsClient)
            {
                DisconnectAndReconnectManager.instance.RequestDisconnectServerRpc(NetworkManager.Singleton.LocalClientId);

                await LeaveSessionAsync(false);

                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }

                SceneManager.LoadScene("MainMenu");
                return;
            }
        }

            await LeaveSessionAsync(NetworkManager.Singleton.IsServer);

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene("MainMenu");
    }

    private async Task LeaveSessionAsync(bool isHost)
    {
        if (currentSession == null)
            return;

        ISession session = currentSession;
        currentSession = null;
        lobbyCode = null;

        try
        {
            if (isHost)
            {
                await session.AsHost().DeleteAsync();
            }
            else
            {
                await session.LeaveAsync();
            }
        }
        catch (Exception e)
        {
            Debug.Log(e);
        }
    }

    public async void KickPlayerSessionSafeAsync()
    {
        await LeaveSessionAsync(false);

        SceneManager.LoadScene("MainMenu");
    }



    //https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.4/manual/basics/connection-approval.html
    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        ulong clientId = request.ClientNetworkId;

        string clientSessionId = Encoding.UTF8.GetString(request.Payload);

        ulong oldClientId = ulong.MaxValue;
        bool isReconnecting = false;
        int removeIndex = -1;

        //check not banned
        for (int i = 0; i < bannedPlayerInfo.Count; i++)
        {
            if (bannedPlayerInfo[i].SessionId == clientSessionId)
            {
                response.Approved = false;
                if(joiningScreen != null)
                {
                    joiningScreen.SetActive(false);
                }
                return;
            }
        }


        //check if previously connected (rejoining)
        for (int i = 0; i < connectedPlayerInfo.Count; i++)
        {
            if (connectedPlayerInfo[i].SessionId == clientSessionId)
            {
                oldClientId = connectedPlayerInfo[i].ClientId;
                isReconnecting = true;
                removeIndex = i;
                break;
            }
        }

        if (isReconnecting)
        {
            connectedPlayerInfo.RemoveAt(removeIndex);

            //handle rejoining player
            if(SceneManager.GetActiveScene().name == "Game")
            {
                response.CreatePlayerObject = false;
                connectedPlayerInfo.Add(new ConnectedPlayersInfo(request.ClientNetworkId, clientSessionId));
                DisconnectAndReconnectManager.instance.StartCoroutine(DisconnectAndReconnectManager.instance.HandleReconnectingPlayer(request.ClientNetworkId, clientSessionId, oldClientId));
            }
            else
            {
                connectedPlayerInfo.Add(new ConnectedPlayersInfo(request.ClientNetworkId, clientSessionId));
                response.CreatePlayerObject = true;
            }
        }
        else
        {
            //create new player
            if(SceneManager.GetActiveScene().name == "Game")
            {
                response.CreatePlayerObject = false;
                connectedPlayerInfo.Add(new ConnectedPlayersInfo(request.ClientNetworkId, clientSessionId));
                DisconnectAndReconnectManager.instance.StartCoroutine(DisconnectAndReconnectManager.instance.HandleNewPlayerJoiningMidgame(request.ClientNetworkId));
            }
            else
            {
                connectedPlayerInfo.Add(new ConnectedPlayersInfo(request.ClientNetworkId, clientSessionId));
                response.CreatePlayerObject = true;
            }
        }


        response.Approved = true;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if(scene.name == "MainMenu")
        {
            MainMenuProperties mmp = FindFirstObjectByType<MainMenuProperties>();
            if(mmp != null)
            {
                playerNameInput = mmp.playerNameInput;
                playerNameInput.text = playerName.ToString();

                lobbyCodeInput = mmp.lobbyCodeInput;

                lobbyNameInput = mmp.lobbyNameInput;
                lobbyNameInput.text = lobbyName;

                joiningScreen = mmp.joiningScreen;
                creatingScreen = mmp.creatingScreen;

                privateLobbyToggle = mmp.privateLobbyToggle;
            }

            ServerBrowser.instance.StartRefreshingServerBrowser();
        }
    }


    private void Update()
    {
        if (NetworkManager.Singleton == null) 
            return;

        //if we are now a connected client of a server
        if (!connectedToServer && NetworkManager.Singleton.IsClient && NetworkManager.Singleton.IsConnectedClient)
        {
            connectedToServer = true;
        }

        //if we are connected and we sudedenyl become unconnected we leave the server and load main menu
        if (connectedToServer && !NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsConnectedClient && !NetworkManager.Singleton.IsListening)
        {
            connectedToServer = false;
            SceneManager.LoadScene("MainMenu");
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

    public string GetLobbyCode()
    {
        return lobbyCode;
    }


    public void AssignInitialPlayerName()
    {
        string value = playerNameInput.text.ToString().Trim();

        playerName = value;
    }


    public void RemoveConnectedPlayer(ulong clientId)
    {
        ConnectedPlayersInfo cpi;
        cpi.ClientId = clientId;
        cpi.SessionId = GetSessionIdForClient(clientId);

        connectedPlayerInfo.Remove(cpi);
    }

    public string GetSessionIdForClient(ulong clientId)
    {
        return connectedPlayerInfo.Find(c => c.ClientId == clientId).SessionId;
    }

    public void AddBannedPlayer(string playerName, ulong clientId)
    {
        string sessionId = GetSessionIdForClient(clientId);

        BannedPlayersInfo ban = new BannedPlayersInfo(playerName, sessionId);

        bannedPlayerInfo.Add(ban);
    }

    public void RemoveBannedPlayer(string playerName)
    {
        bannedPlayerInfo.RemoveAll(b => string.Equals(b.ClientName, playerName, StringComparison.OrdinalIgnoreCase));
    }

    public ISession GetCurrentSession()
    {
        return currentSession;
    }
}
