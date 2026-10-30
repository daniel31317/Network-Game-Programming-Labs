using NUnit.Framework;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static Assets.Scripts.Definitions;
using static UnityEngine.AdaptivePerformance.Provider.AdaptivePerformanceSubsystemDescriptor;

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

    [SerializeField] private GameObject PlayerLobbyPrefab;

    [SerializeField] private Transform blueTeamSpawnPointTransform;
    [SerializeField] private Transform redTeamSpawnPointTransform;
    [SerializeField] private Transform spectatorTeamSpawnPointTransform;


    private List<GameObject> activeUICards = new List<GameObject>();

    public override void OnNetworkSpawn()
    {
        RebuildLobbyCards();
    }

    public void JoinBlueTeam()
    {
        RequestTeamChange(Team.BLUE);
    }


    public void JoinRedTeam()
    {
        RequestTeamChange(Team.RED);
    }


    public void JoinSpectatorTeam()
    {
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
        foreach (var client in NetworkManager.Singleton.ConnectedClients.Values)
        {
            if (client.PlayerObject == null) continue;

            //if there is a lobby players state (there should always be but you never know)
            if (client.PlayerObject.TryGetComponent(out LobbyPlayerState playerState))
            {
                Team currentTeam = playerState.CurrentTeam.Value;

                //get the relative spawn parent of the team
                Transform targetParent = GetSpawnParent(currentTeam);

                //make the new lobby player ui
                GameObject lobbyPlayerUI = Instantiate(PlayerLobbyPrefab, targetParent);

                //make sure scale is correct
                lobbyPlayerUI.transform.localScale = Vector3.one;

                Vector3 oldPos = lobbyPlayerUI.transform.localPosition;
                //offset the more people are in teams
                lobbyPlayerUI.transform.localPosition = new Vector3(oldPos.x, oldPos.y - (100 * numberInTeams[(int)currentTeam]), oldPos.z);

                LobbyPlayer lp = lobbyPlayerUI.GetComponent<LobbyPlayer>();

                //update name of new lobbyplayerui
                lp.SetName(playerState.PlayerName.Value.ToString());

                //we have gained one person in this team
                numberInTeams[(int)currentTeam]++;

                activeUICards.Add(lobbyPlayerUI);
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
