using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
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
    [SerializeField] private List<Transform> bluePlayerSpawns;
    [SerializeField] private List<Transform> redPlayerSpawns;

    [Header("Spectator UI")]
    [SerializeField] private List<GameObject> spectatorHideTheseUi;
    [SerializeField] private GameObject spectatorShowThisUi;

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

    [Header("Spectator")]
    [SerializeField] private GameObject spectatorPrefab;


    private NetworkList<PlayerTeamInfo> playerTeamInfos = new NetworkList<PlayerTeamInfo>();

    //https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.5/manual/advanced-topics/serialization/inetworkserializable.html
    //https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/ca1066
    private struct PlayerTeamInfo : INetworkSerializable, IEquatable<PlayerTeamInfo>
    {
        public ulong ClientId;
        public Team Team;

        public PlayerTeamInfo(ulong clientId, Team t)
        {
            ClientId = clientId;
            Team = t;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Team);
        }

        public bool Equals(PlayerTeamInfo other)
        {
            return ClientId == other.ClientId && Team == other.Team;
        }
    }


    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            return;
        }

        HandleShowingCharacterSelect();

        BuildPlayerTeamInfo();
    }


    private void SpawnNetworkObjects()
    {
        if (!IsServer)
            return;

        //spawn everything and make scoreboard and timer ui
        SpawnTowers(towerPrefab, blueTowerSpawn.position.y, redTowerSpawn.position.y);
        SpawnTowers(walkerPrefab, blueWalkerSpawn.position.y, redWalkerSpawn.position.y);
        SpawnPlayers();
        MinionWaveManager.instance.StartSpawningWaves();
        TimerManager.instance.StartTimer();
        ScoreboardManager.instance.SendScoreboardInformationToEveryone();
    }

    private void SpawnPlayers()
    {
        if (!IsServer)
            return;

        int blueTeamSpawnIndex = 0;
        int redTeamSpawnIndex = 0;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
                continue;
            
            LobbyPlayerState lp = client.PlayerObject.GetComponent<LobbyPlayerState>();

            Team playerTeam = lp.GetPlayerTeam();

            int spawnIndex = playerTeam == Team.BLUE ? blueTeamSpawnIndex : redTeamSpawnIndex;

            Vector3 spawnPoint = GetTeamSpawnPoint(playerTeam, spawnIndex);

            if (playerTeam == Team.BLUE)
                blueTeamSpawnIndex++;
            if (playerTeam == Team.RED)
                redTeamSpawnIndex++;

            Character characterSelected = GetSelectedCharacter(clientId);

            IsCharacterSelectVisibleOwnerRpc(false, RpcTarget.Single(clientId, RpcTargetUse.Temp));

            //if spectator
            if (spawnPoint == Vector3.zero)
            {
                //https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@1.8/api/Unity.Netcode.RpcTarget.html#:~:text=T-,Single(ulong%2C%20RpcTargetUse),-Send%20to%20a
                CreateSpectatorOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
                NetworkTower[] towers = FindObjectsByType<NetworkTower>(FindObjectsSortMode.None);
                //since towers dont move spectators dont recieve show commands so show them
                InterestManager.instance.ShowTowerToSpectators(towers, clientId);
                continue;
            }
                

            GameObject temp = Instantiate(characterPrefabs[(int)characterSelected], spawnPoint, Quaternion.identity);

            NetworkObject netObj = temp.GetComponent<NetworkObject>();

            netObj.SpawnAsPlayerObject(clientId, destroyWithScene: true);

            if (temp.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
            {
                npc.RespawnLocation = spawnPoint;
            }
        }

        
    }


    [Rpc(SendTo.SpecifiedInParams)]
    public void CreateSpectatorOwnerRpc(RpcParams rpcParams)
    {
        GameObject spectator = Instantiate(spectatorPrefab, Vector3.zero, Quaternion.identity);
        characterSelectObj.SetActive(false);

        for(int i = 0; i < spectatorHideTheseUi.Count; i++)
        {
            spectatorHideTheseUi[i].SetActive(false);
        }

        spectatorShowThisUi.SetActive(true);

    }


    private void SpawnTowers(GameObject towerPrefab, float blueTowerSpawnY, float redTowerSpawnY)
    {
        if (!IsServer)
            return;


        List<NetworkObject> returnObjects = new List<NetworkObject>();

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


        MinionWaveManager.instance.AddGameObjectToTargetList(Team.BLUE, blueTower);
        MinionWaveManager.instance.AddGameObjectToTargetList(Team.RED, redTower);

        GameWinDetection.instance.AddTowerToTeam(Team.BLUE, blueTower);
        GameWinDetection.instance.AddTowerToTeam(Team.RED, redTower);
    }

    

    [Rpc(SendTo.Server)]
    public void CheckAllReadyServerRpc()
    {

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var networkClient))
                continue;

            if (!networkClient.PlayerObject)
                continue;

            NetworkObject playerNetObj = networkClient.PlayerObject;

            if (!playerNetObj.gameObject.TryGetComponent<LobbyPlayerState>(out LobbyPlayerState lps))
                continue;

            if (lps.CurrentTeam.Value == Team.SPECTATOR)
                continue;

            //we are not ready so return
            if(!lps.IsReady.Value)
            {
                return;
            }
                                
        }


        SpawnNetworkObjects();
    }



    [Rpc(SendTo.SpecifiedInParams)]
    private void IsCharacterSelectVisibleOwnerRpc(bool isVisible, RpcParams rpcParams)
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


    public Vector3 GetTeamSpawnPoint(Team team, int spawnIndex)
    {
        switch (team)
        {
            case Team.BLUE:
                return bluePlayerSpawns[spawnIndex].position;
            case Team.RED:
                return redPlayerSpawns[spawnIndex].position;
            case Team.SPECTATOR:
                return Vector3.zero;
            default: return Vector3.zero;
        }
    }

    private void HandleShowingCharacterSelect()
    {
        if (!IsServer)
            return;


        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient netClient))
            {
                LobbyPlayerState lps = netClient.PlayerObject.GetComponent<LobbyPlayerState>();

                if (lps != null)
                {
                    if (lps.GetPlayerTeam() == Team.SPECTATOR)
                    {
                        IsCharacterSelectVisibleOwnerRpc(false, RpcTarget.Single(clientId, RpcTargetUse.Temp));
                    }
                    else
                    {
                        IsCharacterSelectVisibleOwnerRpc(true, RpcTarget.Single(clientId, RpcTargetUse.Temp));
                    }
                }
            }
        }
    }



    private void BuildPlayerTeamInfo()
    {
        if (!IsServer)
            return;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                LobbyPlayerState lp = client.PlayerObject.GetComponent<LobbyPlayerState>();
                if (!lp)
                    continue;
                
                playerTeamInfos.Add(new PlayerTeamInfo(clientId, lp.CurrentTeam.Value));
            }
        }
    }



    public Team GetTeam(ulong clientId)
    {
        for(int i = 0; i < playerTeamInfos.Count; i++)
        {
            if (playerTeamInfos[i].ClientId == clientId)
            {
                return playerTeamInfos[i].Team;
            }
        }

        return Team.SPECTATOR;
    }


    public bool HasPlayerInfoTeamSynced()
    {
        if (playerTeamInfos.Count == 0)
        {
            return false;
        }

        return true;

    }


    public void UpdatePlayerInfoTeamList(ulong clientId, ulong oldClientId)
    {
        if (!IsServer)
            return;

        for (int i = 0; i < playerTeamInfos.Count; i++)
        {
            if (playerTeamInfos[i].ClientId == oldClientId)
            {
                PlayerTeamInfo newInfo = playerTeamInfos[i];
                newInfo.ClientId = clientId;
                playerTeamInfos[i] = newInfo;
            }
        }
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
