using NUnit.Framework;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static Assets.Scripts.Definitions;
using static UnityEngine.AdaptivePerformance.Provider.AdaptivePerformanceSubsystemDescriptor;

public class LobbyManager : NetworkBehaviour
{
    [SerializeField] private GameObject PlayerLobbyPrefab;

    [SerializeField] private Transform blueTeamSpawnPointTransform;
    [SerializeField] private Transform redTeamSpawnPointTransform;
    [SerializeField] private Transform spectatorTeamSpawnPointTransform;


    private NetworkVariable<Vector3> blueTeamSpawnPoint = new NetworkVariable<Vector3>();
    private NetworkVariable<Vector3> redTeamSpawnPoint = new NetworkVariable<Vector3>();
    private NetworkVariable<Vector3> spectatorTeamSpawnPoint = new NetworkVariable<Vector3>();

    private List<PlayerLobbyInfo> playerInfos = new List<PlayerLobbyInfo>();

    private struct PlayerLobbyInfo
    {
        public ulong clientId;

        public Team team;

        public GameObject lobbyPlayerObj;
    }

    public void Start()
    {
        if(IsServer)
        {
            blueTeamSpawnPoint.Value = blueTeamSpawnPointTransform.localPosition;
            redTeamSpawnPoint.Value = redTeamSpawnPointTransform.localPosition;
            spectatorTeamSpawnPoint.Value = spectatorTeamSpawnPointTransform.localPosition;
        }
    }

    public void JoinBlueTeam()
    {
        JoinTeamRpc(Team.BLUE, NetworkManager.LocalClientId);
    }


    public void JoinRedTeam()
    {
        JoinTeamRpc(Team.RED, NetworkManager.LocalClientId);
    }


    public void JoinSpectatorTeam()
    {
        JoinTeamRpc(Team.SPECTATOR, NetworkManager.LocalClientId);
    }



    [Rpc(SendTo.Everyone)]
    private void JoinTeamRpc(Team team, ulong clientId)
    {
        Vector3 spawnPoint = Vector3.zero;

        Transform spawnParent = null;

        switch (team)
        {
            case Team.BLUE:
                spawnPoint = blueTeamSpawnPoint.Value;

                if(IsServer)
                {
                   blueTeamSpawnPoint.Value = new Vector3(
                   blueTeamSpawnPoint.Value.x,
                   blueTeamSpawnPoint.Value.y - 100,
                   blueTeamSpawnPoint.Value.z
                   );
                }
                

                spawnParent = blueTeamSpawnPointTransform.parent;

                break;
            case Team.RED:
                spawnPoint = redTeamSpawnPoint.Value;

                if (IsServer)
                {
                    redTeamSpawnPoint.Value = new Vector3(
                    redTeamSpawnPoint.Value.x,
                    redTeamSpawnPoint.Value.y - 100,
                    redTeamSpawnPoint.Value.z
                    );
                }
                spawnParent = redTeamSpawnPointTransform.parent;

                break;
            case Team.SPECTATOR:
                spawnPoint = spectatorTeamSpawnPoint.Value;

                spectatorTeamSpawnPoint.Value = new Vector3(
                   spectatorTeamSpawnPoint.Value.x,
                   spectatorTeamSpawnPoint.Value.y - 100,
                   spectatorTeamSpawnPoint.Value.z
                   );

                spawnParent = spectatorTeamSpawnPointTransform.parent;

                break;
        }

        PlayerLobbyInfo pi = playerInfos.Find(p => p.clientId == OwnerClientId);

        if(pi.lobbyPlayerObj)
        {
            pi.lobbyPlayerObj.transform.SetParent(spawnParent);
            pi.lobbyPlayerObj.transform.localPosition = spawnPoint;
            pi.lobbyPlayerObj.transform.localScale = Vector3.one;
            pi.team = team;
        }
        else
        {
            GameObject temp = Instantiate(PlayerLobbyPrefab);

            temp.transform.SetParent(spawnParent);
            temp.transform.localPosition = spawnPoint;
            temp.transform.localScale = Vector3.one;

            temp.GetComponent<LobbyPlayer>().SetName(NetworkGameManager.instance.GetPlayerName());

            PlayerLobbyInfo info = new PlayerLobbyInfo();
            info.clientId = OwnerClientId;
            info.lobbyPlayerObj = temp;
            info.team = team;

            playerInfos.Add(info);
        }

    }

}
