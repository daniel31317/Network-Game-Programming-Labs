using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using static Definitions;
using System;
using TMPro;

public class GameWinDetection : NetworkBehaviour
{
    public static GameWinDetection instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }

        gameOverUI.SetActive(false);
    }

    private List<GameObject> redTowers = new List<GameObject>();
    private List<GameObject> blueTowers = new List<GameObject>();

    [SerializeField] private GameObject gameOverUI;
    [SerializeField] private GameObject readyUpButton;
    [SerializeField] private TMP_Text gameOverText;
    [SerializeField] private GameObject returnToLobbyButton;

    public override void OnNetworkSpawn()
    {
        if(!IsServer)
        {
            //destroy this button for veryone except server
            Destroy(returnToLobbyButton);
        }
    }


    public void AddTowerToTeam(Team team, GameObject tower)
    {
        if (!IsServer)
            return;


        if(team == Team.BLUE)
        {
            blueTowers.Add(tower);
        }
        else if (team == Team.RED)
        {
            redTowers.Add(tower);
        }
    }


    //if no tower on team then other team has won
    public void RemoveTowerFromTeam(Team team, GameObject tower)
    {
        if (!IsServer)
            return;


        if (team == Team.BLUE)
        {
            blueTowers.Remove(tower);
            if(blueTowers.Count == 0)
            {
                ShowWinningUIEveryoneRpc(Team.RED);
            }
        }
        else if (team == Team.RED)
        {
            redTowers.Remove(tower);
            if (redTowers.Count == 0)
            {
                ShowWinningUIEveryoneRpc(Team.BLUE);
            }
        }

        HandleHidingReadyUpButtonForSpectators();
    }



    [Rpc(SendTo.Everyone)]
    public void ShowWinningUIEveryoneRpc(Team winningTeam)
    {
        gameOverUI.SetActive(true);

        if(winningTeam == Team.BLUE)
        {
            gameOverText.text = "BLUE TEAM WIN";
            gameOverText.color = Color.blue;
        }
        else if (winningTeam == Team.RED)
        {
            gameOverText.text = "RED TEAM WIN";
            gameOverText.color = Color.red;
        }

        TimerManager.instance.StopTimer();

    }


    private void HandleHidingReadyUpButtonForSpectators()
    {
        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var networkClient))
            {
                NetworkObject playerNetObj = networkClient.PlayerObject;

                if (playerNetObj == null)
                {
                    HideReadyUpButtonForSpectatorsOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
                    continue;
                }


                

                if (playerNetObj.gameObject.TryGetComponent<LobbyPlayerState>(out LobbyPlayerState lps))
                {
                    if (lps.GetPlayerTeam() == Team.SPECTATOR)
                    { 
                        HideReadyUpButtonForSpectatorsOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
                    }
                }

            }

        }
    }



    [Rpc(SendTo.SpecifiedInParams)]
    private void HideReadyUpButtonForSpectatorsOwnerRpc(RpcParams rpcParams)
    {
        readyUpButton.SetActive(false);
    }



    public void CheckAllReady()
    {
        if (!IsServer)
            return;

        int count = 0;
        int amountNeededToBeReady = 0;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var networkClient))
            {
                NetworkObject playerNetObj = networkClient.PlayerObject;

                if(playerNetObj == null)
                {
                    continue;
                }

                if (playerNetObj.gameObject.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
                {
                    amountNeededToBeReady++;

                    if (npc.GetReturnToLobbyState())
                    {
                        count++;
                    }
                }

            }

        }


        if (amountNeededToBeReady > 0 && amountNeededToBeReady == count)
        {
            ReturnToLobby();
        }
    }


    public void ReturnToLobby()
    {
        if (!IsServer)
            return;


        if (IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            SwitchToLobbyVoiceChatEveryoneRpc();
        }
        else
        {
            VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Lobby);
        }

        NetworkManager.Singleton.SceneManager.LoadScene(
                "Lobby",
                UnityEngine.SceneManagement.LoadSceneMode.Single);

    }



    [Rpc(SendTo.Everyone)]
    private void SwitchToLobbyVoiceChatEveryoneRpc()
    {
        VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Lobby);
    }



}
