using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;


public class PlayerSpawnerManager : NetworkBehaviour
{
    public static PlayerSpawnerManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }



    [SerializeField] private List<GameObject> characterPrefabs;
    [SerializeField] private Transform blueSpawn;
    [SerializeField] private Transform redSpawn;

    [Header("Character Select")]
    [SerializeField] private GameObject characterSelectObj;

    [SerializeField] private GameObject towerPrefab;
    [SerializeField] private Transform blueTowerSpawn;
    [SerializeField] private Transform redTowerSpawn;


    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            return;
        }

        IsCharacterSelectVisibleEveryoneRpc(true);


    }


    private void SpawnNetworkObjects()
    {
        if (!IsServer)
            return;

        SpawnPlayers();
        SpawnTowers();
    }

    private void SpawnPlayers()
    {
        if (!IsServer)
            return;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {

            Transform spawnPoint = GetTeamSpawnPoint(clientId);

            Character characterSelected = GetSelectedCharacter(clientId);

            Debug.Log($"Character Selected: {characterSelected}");

            //skip if spectator
            if (spawnPoint == null)
                continue;

            GameObject temp = Instantiate(characterPrefabs[(int)characterSelected], spawnPoint.position, spawnPoint.rotation);

            NetworkObject netObj = temp.GetComponent<NetworkObject>();

            netObj.SpawnAsPlayerObject(clientId, destroyWithScene: true);

            if (temp.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
            {
                npc.RespawnLocation = spawnPoint.position;
            }
        }

        IsCharacterSelectVisibleEveryoneRpc(false);
    }




    private void SpawnTowers()
    {
        if (!IsServer)
            return;

        //blue tower
        GameObject blueTower = Instantiate(towerPrefab, new Vector3(blueTowerSpawn.position.x, blueTowerSpawn.position.y, 0), Quaternion.identity);

        NetworkObject netObj = blueTower.GetComponent<NetworkObject>();

        netObj.Spawn(destroyWithScene: true);

        //red tower
        GameObject redTower = Instantiate(towerPrefab, new Vector3(redTowerSpawn.position.x, redTowerSpawn.position.y, 0), Quaternion.identity);

        netObj = redTower.GetComponent<NetworkObject>();

        netObj.Spawn(destroyWithScene: true);


        //set teams
        if (blueTower.TryGetComponent<TowerGuardian>(out TowerGuardian btg))
        {
            //change back but easier for testing
            btg.SetTeam(Team.RED);
        }
        if (redTower.TryGetComponent<TowerGuardian>(out TowerGuardian rtg))
        {
            rtg.SetTeam(Team.RED);
        }
    }


    [Rpc(SendTo.Server)]
    public void CheckAllReadyServerRpc()
    {

        int count = 0;
        int amountNeededToBeReady = 0;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var networkClient))
            {
                NetworkObject playerNetObj = networkClient.PlayerObject;

                if (playerNetObj.gameObject.TryGetComponent<LobbyPlayerState>(out LobbyPlayerState lps))
                {
                    if(lps.CurrentTeam.Value == Team.BLUE || lps.CurrentTeam.Value == Team.RED)
                    {
                        amountNeededToBeReady++;

                        if(lps.IsReady.Value)
                        {
                            count++;
                        }
                    }
                }
                
            }

        }


        if(amountNeededToBeReady == count)
        {
            SpawnNetworkObjects();
        }
    }



    [Rpc(SendTo.Everyone)]
    private void IsCharacterSelectVisibleEveryoneRpc(bool isVisible)
    {
        characterSelectObj.SetActive(isVisible);
    }


    //called on buttons
    public void SelectCharacter(int character)
    {
        NetworkObject localPlayerObj = NetworkManager.Singleton.LocalClient?.PlayerObject;

        if (localPlayerObj != null)
        {
            if (localPlayerObj.TryGetComponent<LobbyPlayerState>(out LobbyPlayerState lps))
            {
                lps.SetCharacterSelectedServerRpc((Character)character);
            }
        }
    }


    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton && NetworkManager.Singleton.SceneManager != null)
        {
            //NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= SpawnPlayers;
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

        switch (team)
        {
            case Team.BLUE:
                return blueSpawn;
            case Team.RED:
                return redSpawn;
            case Team.SPECTATOR:
                return null;
            default: return null;
        }
    }

    public Team GetTeam(ulong clientId)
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

        return team;
    }




    public Character GetSelectedCharacter(ulong clientId)
    {
        Character c = Character.RANDOM;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            LobbyPlayerState lp = client.PlayerObject.GetComponent<LobbyPlayerState>();
            if (lp)
            {
                c = lp.CharacterSelected.Value;
            }
        }

        if(c == Character.RANDOM)
        {
            int randCharacter = (int)Random.Range(0, 3);

            c = (Character)randCharacter;
        }


        return c;
    }



    public FixedString64Bytes GetPlayerName(ulong clientId)
    {
        FixedString64Bytes s = $"Player {clientId}";

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            LobbyPlayerState lp = client.PlayerObject.GetComponent<LobbyPlayerState>();
            if (lp)
            {
                s = lp.PlayerName.Value;
            }
        }


        return s;
    }

}
