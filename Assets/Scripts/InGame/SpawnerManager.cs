using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;


public class SpawnerManager : NetworkBehaviour
{
    public static SpawnerManager instance;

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

    [Header("Tower")]
    [SerializeField] private GameObject towerPrefab;
    [SerializeField] private Transform blueTowerSpawn;
    [SerializeField] private Transform redTowerSpawn;

    [Header("Walker")]
    [SerializeField] private GameObject walkerPrefab;
    [SerializeField] private Transform blueWalkerSpawn;
    [SerializeField] private Transform redWalkerSpawn;

    [Header("Minion")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private List<Transform> blueMinionSpawns;
    [SerializeField] private List<Transform> redMinionSpawns;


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
        SpawnTowers(towerPrefab, blueTowerSpawn.position.y, redTowerSpawn.position.y);
        SpawnTowers(walkerPrefab, blueWalkerSpawn.position.y, redWalkerSpawn.position.y);
        SpawnMinions();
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




    private void SpawnTowers(GameObject towerPrefab, float blueTowerSpawnY, float redTowerSpawnY)
    {
        if (!IsServer)
            return;

        //blue tower
        GameObject blueTower = Instantiate(towerPrefab, new Vector3(0, blueTowerSpawnY, 0), Quaternion.identity);

        NetworkObject netObj = blueTower.GetComponent<NetworkObject>();

        netObj.Spawn(destroyWithScene: true);

        //red tower
        GameObject redTower = Instantiate(towerPrefab, new Vector3(0, redTowerSpawnY, 0), Quaternion.identity);

        netObj = redTower.GetComponent<NetworkObject>();

        netObj.Spawn(destroyWithScene: true);



        //set teams
        if (blueTower.TryGetComponent<NetworkTower>(out NetworkTower btg))
        {
            btg.SetTeam(Team.BLUE);
        }
        if (redTower.TryGetComponent<NetworkTower>(out NetworkTower rtg))
        {
            rtg.SetTeam(Team.RED);
        }
    }


    private void SpawnMinions()
    {
        if (!IsServer)
            return;

        for(int i = 0; i < blueMinionSpawns.Count; i++)
        {
            GameObject minion = Instantiate(minionPrefab, blueMinionSpawns[i].position, Quaternion.identity);

            NetworkObject netObj = minion.GetComponent<NetworkObject>();

            netObj.Spawn(destroyWithScene: true);
        }


        for(int i = 0; i < redMinionSpawns.Count; i++)
        {
            GameObject minion = Instantiate(minionPrefab, redMinionSpawns[i].position, Quaternion.identity);

            NetworkObject netObj = minion.GetComponent<NetworkObject>();

            netObj.Spawn(destroyWithScene: true);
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

                Debug.Log($"lp {lp}, team {team}");

                return team;
            }



            NetworkPlayerCharacter npc = client.PlayerObject.GetComponent<NetworkPlayerCharacter>();

            if (npc)
            {
                team = npc.GetPlayerTeam();

                Debug.Log($"npc {npc}, team {team}");

                return team;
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
            int randCharacter = (int)UnityEngine.Random.Range(0, 3);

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
