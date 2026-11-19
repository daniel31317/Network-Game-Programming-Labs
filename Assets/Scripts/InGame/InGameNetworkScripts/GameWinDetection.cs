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
    [SerializeField] private TMP_Text gameOverText;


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

                if (playerNetObj.gameObject.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
                {
                    if (npc.GetPlayerTeam() == Team.BLUE || npc.GetPlayerTeam() == Team.RED)
                    {
                        amountNeededToBeReady++;

                        if (npc.GetReturnToLobbyState())
                        {
                            count++;
                        }
                    }
                }

            }

        }


        if (amountNeededToBeReady > 0 && amountNeededToBeReady == count)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(
                "Lobby",
                UnityEngine.SceneManagement.LoadSceneMode.Single);
        }
    }

}
