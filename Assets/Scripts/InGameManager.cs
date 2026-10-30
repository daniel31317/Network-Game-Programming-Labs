using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;


public class InGameManager : NetworkBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform blueSpawn;
    [SerializeField] private Transform redSpawn;


    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            return;
        }

        NetworkManager.SceneManager.OnLoadEventCompleted += SpawnPlayers;
    }

    private void SpawnPlayers(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        foreach (ulong clientId in clientsCompleted)
        {

            Transform spawnPoint = GetTeamSpawnPoint(clientId);

            //skip if spectator
            if (spawnPoint == null)
                continue;

            GameObject temp = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);

            NetworkObject netObj = temp.GetComponent<NetworkObject>();

            netObj.SpawnAsPlayerObject(clientId, destroyWithScene: true);
        }
    }


    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= SpawnPlayers;
        }
    }


    public Transform GetTeamSpawnPoint(ulong clientId)
    {
        Team team = Team.BLUE;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            LobbyPlayerState lp = client.PlayerObject.GetComponent<LobbyPlayerState>();
            if (lp)
            {
                team = lp.CurrentTeam.Value;
            }
        }

        switch(team)
        {
            case Team.BLUE:
                return blueSpawn;
            case Team.RED:
                return redSpawn;
            case Team.SPECTATOR:
                return null;
            default:return null;
        }
    }

}
