using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;

public class LobbyManager : NetworkBehaviour
{
    public static LobbyManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    [SerializeField] private GameObject PlayerLobbyUIPrefab;
    [SerializeField] private GameObject LobbyPlayerPrefab;
    [SerializeField] public GameObject ReadyUpButton;

    [SerializeField] private Transform blueTeamSpawnPointTransform;
    [SerializeField] private Transform redTeamSpawnPointTransform;
    [SerializeField] private Transform spectatorTeamSpawnPointTransform;


    private struct BackToLobbyRecord
    {
        public ulong ClientId;
        public Team TeamInGame;
    }


    private List<GameObject> activeUICards = new List<GameObject>();
    private List<BackToLobbyRecord> backToLobbyRecords = new List<BackToLobbyRecord>();


    public override void OnNetworkSpawn()
    {
        RebuildLobbyCards();

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        }

        if(IsServer)
        {
            //when going back to lobby destroy old card info and make new ones based on it
            DestroyOldLobbyPlayersStates();

            foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClients.Values)
            {
                if (client.PlayerObject == null)
                {
                    HandleClientConnected(client.ClientId);
                }
            }
        }
    }


    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }


    private void HandleClientConnected(ulong clientId)
    {
        if (!IsServer) 
            return;


        //create new clien objects if its not null (new joining player)
        NetworkClient client = NetworkManager.Singleton.ConnectedClients[clientId];

        if (client.PlayerObject != null) 
            return;

        GameObject temp = Instantiate(LobbyPlayerPrefab, Vector3.zero, Quaternion.identity);
        NetworkObject netObj = temp.GetComponent<NetworkObject>();
        netObj.SpawnAsPlayerObject(clientId, destroyWithScene: false);

        LobbyPlayerState lps = temp.GetComponent<LobbyPlayerState>();

        //check old lobby records and set team based on it
        Team t = backToLobbyRecords.Find(b => b.ClientId == clientId).TeamInGame;

        BackToLobbyRecord theoreticalRecord;
        theoreticalRecord.ClientId = clientId;
        theoreticalRecord.TeamInGame = t;

        if(backToLobbyRecords != null && backToLobbyRecords.Count > 0 && backToLobbyRecords.Contains(theoreticalRecord))
        {
            lps.CurrentTeam.Value = t;
        }
        else
        {
            lps.CurrentTeam.Value = Team.SPECTATOR;
        }


        StartCoroutine(SetClientPlayerObject(clientId, netObj));

        JoinLobbyVoiceChatOwnerRpc(VoiceChatChannel.Lobby, RpcTarget.Single(clientId, RpcTargetUse.Temp));
    }



    [Rpc(SendTo.SpecifiedInParams)]
    private void JoinLobbyVoiceChatOwnerRpc(VoiceChatChannel channel, RpcParams param)
    {
        StartCoroutine(WaitToJoinChannel(channel));
    }

    //wait unitl logged in before switching channel
    private IEnumerator WaitToJoinChannel(VoiceChatChannel channel)
    {
        while (NetworkGameManager.instance.GetCurrentSession() == null || VoiceChatManager.instance == null || !VoiceChatManager.instance.GetLoggedIn())
        {
            yield return null;
        }

        VoiceChatManager.instance.SwitchChannelSafe(channel);
    }


    //remove player card on disconnect
    private void HandleClientDisconnected(ulong clientId)
    {
        RebuildLobbyCards();

        if (!IsServer)
            return;

        ClientRebuildLobbyCardsNotServerRpc();

        NetworkGameManager.instance.RemoveConnectedPlayer(clientId);
    }

    [Rpc(SendTo.NotServer)]
    private void ClientRebuildLobbyCardsNotServerRpc()
    {
        RebuildLobbyCards();
    }



    //wait until client is connected to give them player object
    private IEnumerator SetClientPlayerObject(ulong clientid, NetworkObject no)
    {
        while (!NetworkManager.ConnectedClients.TryGetValue(clientid, out NetworkClient c))
        {
            yield return null;
        }

        if (NetworkManager.ConnectedClients.TryGetValue(clientid, out NetworkClient client))
        {
            client.PlayerObject = no;
        }
         
    }

    public void JoinBlueTeam()
    {
        ReadyUpButton.SetActive(true);
        RequestTeamChange(Team.BLUE);
    }


    public void JoinRedTeam()
    {
        ReadyUpButton.SetActive(true);
        RequestTeamChange(Team.RED);
    }


    public void JoinSpectatorTeam()
    {
        ReadyUpButton.SetActive(false);
        ReadyUpButton.GetComponent<ReadyUp>().SetReadyStateLobbyOnly(false);
        RequestTeamChange(Team.SPECTATOR);
    }


    public void RebuildLobbyCards()
    {
        //amount of people in each team
        int[] numberInTeams = { 0, 0, 0 };

        //destroy current cards
        foreach (GameObject card in activeUICards)
        {
            Destroy(card);
        }
        activeUICards.Clear();

        if (NetworkManager.Singleton == null) return;

        //for each client
        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClients.Values)
        {
            if (client.PlayerObject == null) 
                continue;

            //if there is a lobby players state (there should always be but you never know)
            if (client.PlayerObject.TryGetComponent(out LobbyPlayerState playerState))
            {
                Team currentTeam = playerState.CurrentTeam.Value;

                //get the relative spawn parent of the team
                Transform targetParent = GetSpawnParent(currentTeam);

                //make the new lobby player ui
                GameObject lobbyPlayerUI = Instantiate(PlayerLobbyUIPrefab, targetParent);

                //make sure scale is correct
                lobbyPlayerUI.transform.localScale = Vector3.one;

                Vector3 oldPos = lobbyPlayerUI.transform.localPosition;
                //offset the more people are in teams
                lobbyPlayerUI.transform.localPosition = new Vector3(oldPos.x, oldPos.y - (100 * numberInTeams[(int)currentTeam]), oldPos.z);

                LobbyPlayer lp = lobbyPlayerUI.GetComponent<LobbyPlayer>();

                //update name of new lobby player ui
                lp.SetName(playerState.PlayerName.Value.ToString());
                lp.SetReadyStatus(playerState.GetReadyStatus());
                if(currentTeam == Team.SPECTATOR)
                {
                    lp.ShowReadyStatus(false);
                }
                else
                {
                    lp.ShowReadyStatus(true);
                }

                //we have gained one person in this team
                numberInTeams[(int)currentTeam]++;

                activeUICards.Add(lobbyPlayerUI);
            }
        }
    }


    public void DestroyOldLobbyPlayersStates()
    {
        if (!IsServer)
            return;

        LobbyPlayerState[] lobbyPlayerStates = Object.FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);
        backToLobbyRecords = new List<BackToLobbyRecord>();

        for (int i = 0; i < lobbyPlayerStates.Length; i++)
        {
            BackToLobbyRecord record;
            record.ClientId = lobbyPlayerStates[i].GetServerOwnerId();
            record.TeamInGame = lobbyPlayerStates[i].GetPlayerTeam();
            backToLobbyRecords.Add(record);

            if (lobbyPlayerStates[i].TryGetComponent<NetworkObject>(out NetworkObject no))
            {
                no.Despawn();
            }
        }
    }


    //returns parent relative to the right team
    private Transform GetSpawnParent(Team team)
    {
        switch (team)
        {
            case Team.BLUE: return blueTeamSpawnPointTransform;
            case Team.RED: return redTeamSpawnPointTransform;
            case Team.SPECTATOR: return spectatorTeamSpawnPointTransform;
            default: return null;
        }
    }


    //requests a team change and if its valid rpc it to server 
    private void RequestTeamChange(Team team)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null)
        {
            NetworkObject localPlayerObj = NetworkManager.Singleton.LocalClient.PlayerObject;
            if (localPlayerObj != null && localPlayerObj.TryGetComponent(out LobbyPlayerState lp))
            {
                lp.RequestTeamChangeServerRpc(team);
            }
        }
    }
}
