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
        //destroy current cards
        foreach (GameObject card in activeUICards)
        {
            Destroy(card);
        }
        activeUICards.Clear();

        if (NetworkManager.Singleton == null) return;

        foreach (var client in NetworkManager.Singleton.ConnectedClients.Values)
        {
            if (client.PlayerObject == null) continue;

            if (client.PlayerObject.TryGetComponent(out LobbyPlayerState playerState))
            {
                Transform targetParent = GetSpawnParent(playerState.CurrentTeam.Value);

                GameObject newCard = Instantiate(PlayerLobbyPrefab, targetParent);

                newCard.transform.localScale = Vector3.one;

                LobbyPlayer lp = newCard.GetComponent<LobbyPlayer>();
                lp.SetName(playerState.PlayerName.Value.ToString());

                activeUICards.Add(newCard);
            }
        }
    }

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


    private void RequestTeamChange(Team team)
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null)
        {
            var localPlayerObj = NetworkManager.Singleton.LocalClient.PlayerObject;
            if (localPlayerObj != null && localPlayerObj.TryGetComponent<LobbyPlayerState>(out var state))
            {
                state.RequestTeamChangeServerRpc(team);
            }
        }
    }

}
