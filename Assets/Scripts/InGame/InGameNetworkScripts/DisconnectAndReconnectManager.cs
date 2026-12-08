using System.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;

public class DisconnectAndReconnectManager : NetworkBehaviour
{
    public static DisconnectAndReconnectManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    [SerializeField] private GameObject LobbyPlayerPrefab;

    public void DisconnectPlayer(ulong clientId, bool disconnect)
    {
        if (!IsServer)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var clientLeaving))
            return;

        if (clientLeaving.PlayerObject == null)
            return;

        GameObject playerObj = clientLeaving.PlayerObject.gameObject;

        if(playerObj == null)
            return;

        //stop player object form disappearing
        if (playerObj.TryGetComponent<NetworkObject>(out NetworkObject no))
        {
            no.DontDestroyWithOwner = true;
            no.RemoveOwnership();
        }

        if(playerObj.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
        {
            npc.SetDisconnectedState(true);
            ChatManager.instance.SendDisconnectedMessage(npc.GetPlayerName(), Color.red);
        }

        //freeze rigidbody so you cant play football with them
        if (playerObj.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb2d))
        {
            rb2d.constraints = RigidbodyConstraints2D.FreezeAll;
        }


        //keep lobby player state since it wont be player object but still need it
        LobbyPlayerState[] lobbyPlayers = FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);

        for(int i = 0; i < lobbyPlayers.Length; i++)
        {
            if(lobbyPlayers[i].TryGetComponent<NetworkObject>(out NetworkObject lpno))
            {
                if (lpno.OwnerClientId == clientId)
                {
                    lpno.DontDestroyWithOwner = true;
                    lpno.RemoveOwnership();
                }
            }
        }

        if(disconnect)
        {
            NetworkManager.Singleton.DisconnectClient(clientId);
        }
    }



    public IEnumerator HandleReconnectingPlayer(ulong clientId, string clientSessionId, ulong oldClientId)
    {
        if (IsServer)
        {
            //wait for end of frame so that the response is correct
            yield return new WaitForEndOfFrame();

            //since normal find objects of type all was giving error
            NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);


            bool foundNpc = false;

            for (int i = 0; i < players.Length; i++)
            {
                //foudn old player body
                if (players[i].GetSessionIdForPlayer() == clientSessionId)
                {
                    //update info
                    SpawnerManager.instance.UpdatePlayerInfoTeamList(clientId, oldClientId);

                    InterestManager.instance.HandlePlayerReconnecting(oldClientId, clientId);

                    players[i].SetServerOwnerClientId(clientId);

                    GameObject playerObj = players[i].gameObject;

                    //cahnge owner of player to connected player
                    if (playerObj.TryGetComponent<NetworkObject>(out NetworkObject no))
                    {
                        no.DontDestroyWithOwner = false;
                        no.NetworkShow(clientId);
                        no.ChangeOwnership(clientId);
                    }

                    players[i].SetDisconnectedState(false);
                    if (playerObj.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb2d))
                    {
                        //keep rotation frozen
                        rb2d.constraints = RigidbodyConstraints2D.FreezeRotation;
                    }

                    foundNpc = true;
                    ChatManager.instance.SendReconnectedMessage(players[i].GetPlayerName(), Color.limeGreen);
                    StartCoroutine(SetClientPlayerObject(clientId, no));
                    RemapScoreboardEveryoneButReconnectedRpc(oldClientId, clientId, players[i].GetPlayerTeam(), RpcTarget.Not(clientId, RpcTargetUse.Temp));
                    JoinVoiceChatTeamOwnerRpc(players[i].GetPlayerTeam(), RpcTarget.Single(clientId, RpcTargetUse.Temp));

                }
            }



            //transfrer lobby player state as well so they still join right team on back to lobby
            LobbyPlayerState[] lobbyPlayers = FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);

            for (int i = 0; i < lobbyPlayers.Length; i++)
            {
                if (lobbyPlayers[i].GetSessionId() == clientSessionId)
                {
                    if (lobbyPlayers[i].TryGetComponent<NetworkObject>(out NetworkObject lpno))
                    {
                        lpno.DontDestroyWithOwner = false;
                        lpno.NetworkShow(clientId);
                        lpno.ChangeOwnership(clientId);
                    }

                    lobbyPlayers[i].RemapServerOwnerId(clientId);
                    if(!foundNpc)
                    {
                        StartCoroutine(SetClientPlayerObject(clientId, lpno));
                        JoinVoiceChatTeamOwnerRpc(lobbyPlayers[i].GetPlayerTeam(), RpcTarget.Single(clientId, RpcTargetUse.Temp));
                        if (lobbyPlayers[i].GetPlayerTeam() == Team.SPECTATOR)
                        {
                            SpawnerManager.instance.CreateSpectatorOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
                        }
                    }
                    yield break;
                }
            }



            //not found a player since havent broken from coroutine
            CreateNewPlayer(clientId);

        }
    }


    [Rpc(SendTo.SpecifiedInParams)]
    private void RemapScoreboardEveryoneButReconnectedRpc(ulong oldClientId, ulong newClientId, Team team, RpcParams param)
    {
        ScoreboardManager.instance.RemapScoreboardEntry(oldClientId, newClientId, team);
    }


    [Rpc(SendTo.SpecifiedInParams)]
    private void JoinVoiceChatTeamOwnerRpc(Team team, RpcParams param)
    {
        StartCoroutine(WaitUntilJoinedLobbyVoiceChat(team));
    }


    private IEnumerator WaitUntilJoinedLobbyVoiceChat(Team team)
    {
        while(NetworkGameManager.instance.GetCurrentSession() == null || VoiceChatManager.instance == null || !VoiceChatManager.instance.GetLoggedIn())
        {
            yield return null;
        }

        switch (team)
        {
            case Team.BLUE:
                VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Blue);
                break;
            case Team.RED:
                VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Red);
                break;
            case Team.SPECTATOR:
                VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Lobby);
                break;
            default: 
                break;
        }
    }


    public IEnumerator HandleNewPlayerJoiningMidgame(ulong clientId)
    {
        while (NetworkManager.Singleton != null && !NetworkManager.Singleton.ConnectedClients.ContainsKey(clientId))
        {
            yield return null;
        }


        CreateNewPlayer(clientId);

    }



    public void CreateNewPlayer(ulong clientId)
    {
        if (!IsServer)
            return;

        GameObject temp = Instantiate(LobbyPlayerPrefab, Vector3.zero, Quaternion.identity);
        NetworkObject netObj = temp.GetComponent<NetworkObject>();
        netObj.SpawnAsPlayerObject(clientId, destroyWithScene: false);

        LobbyPlayerState lps = temp.GetComponent<LobbyPlayerState>();

        lps.CurrentTeam.Value = Team.SPECTATOR;
        
        StartCoroutine(SetClientPlayerObject(clientId, netObj, true));

        SpawnerManager.instance.CreateSpectatorOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));

        JoinVoiceChatTeamOwnerRpc(Team.SPECTATOR, RpcTarget.Single(clientId, RpcTargetUse.Temp));
    }


    private IEnumerator SetClientPlayerObject(ulong clientid, NetworkObject no, bool newClient = false)
    {
        while(!NetworkManager.ConnectedClients.TryGetValue(clientid, out NetworkClient c))
        {
            yield return null;
        }
        
        if(NetworkManager.ConnectedClients.TryGetValue(clientid, out NetworkClient client))
        {
            client.PlayerObject = no;
        }

    }


    [Rpc(SendTo.Server)]
    public void RequestDisconnectServerRpc(ulong clientId)
    {
        DisconnectPlayer(clientId, true);
    }




}
