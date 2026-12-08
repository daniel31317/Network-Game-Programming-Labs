using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class ScoreboardManager : NetworkBehaviour
{
    private struct ScoreboardEntry
    {
        public ulong clientId;
        public GameObject scoreboardRow;
        public ScoreboardRowProperties scoreboardProperties;
    } 


    public static ScoreboardManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    [SerializeField] private Transform blueTeamContent;
    [SerializeField] private Transform redTeamContent;
    [SerializeField] private GameObject scoreboardRowPrefab;

    private List<ScoreboardEntry> blueTeam = new List<ScoreboardEntry>();
    private List<ScoreboardEntry> redTeam = new List<ScoreboardEntry>();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            return;

        //client request (mainly for rejoining spectators)
        RequestScoreboardInformationServerRpc(NetworkManager.Singleton.LocalClientId);
    }

    [Rpc(SendTo.Everyone)]
    public void UpdateScoreboardEntryEveryoneRpc(ulong clientId, int kills, int deaths, int assists)
    {
        ScoreboardManager.instance.WriteKillsToScoreboard(clientId, kills);
        ScoreboardManager.instance.WriteDeathsToScoreBoard(clientId, deaths);
        ScoreboardManager.instance.WriteAssistsToScoreBoard(clientId, assists);
    }

    public void CreatePlayerRow(ulong clientId, string playerName, Team team)
    {
        if(team == Team.BLUE)
        {
            GameObject temp = Instantiate(scoreboardRowPrefab, blueTeamContent);

            ScoreboardRowProperties sbp = temp.GetComponent<ScoreboardRowProperties>();
            sbp.PlayerNameTextBox.text = playerName;

            ScoreboardEntry entry;
            entry.clientId = clientId;
            entry.scoreboardRow = temp;
            entry.scoreboardProperties = sbp;

            blueTeam.Add(entry);

        }
        else if(team == Team.RED)
        {
            GameObject temp = Instantiate(scoreboardRowPrefab, redTeamContent);

            ScoreboardRowProperties sbp = temp.GetComponent<ScoreboardRowProperties>();
            sbp.PlayerNameTextBox.text = playerName;

            ScoreboardEntry entry;
            entry.clientId = clientId;
            entry.scoreboardRow = temp;
            entry.scoreboardProperties = sbp;

            redTeam.Add(entry);
        }
    }


    public void CreatePlayerRowWithStats(ulong clientId, string playerName, Team team, int kills, int deaths, int assists)
    {
        if (team == Team.BLUE)
        {
            GameObject temp = Instantiate(scoreboardRowPrefab, blueTeamContent);

            ScoreboardRowProperties sbp = temp.GetComponent<ScoreboardRowProperties>();
            sbp.PlayerNameTextBox.text = playerName;
            sbp.KillsTextBox.text = kills.ToString();
            sbp.DeathsTextBox.text = deaths.ToString();
            sbp.AssistsTextBox.text = assists.ToString();

            ScoreboardEntry entry;
            entry.clientId = clientId;
            entry.scoreboardRow = temp;
            entry.scoreboardProperties = sbp;

            blueTeam.Add(entry);

        }
        else if (team == Team.RED)
        {
            GameObject temp = Instantiate(scoreboardRowPrefab, redTeamContent);

            ScoreboardRowProperties sbp = temp.GetComponent<ScoreboardRowProperties>();
            sbp.PlayerNameTextBox.text = playerName;
            sbp.KillsTextBox.text = kills.ToString();
            sbp.DeathsTextBox.text = deaths.ToString();
            sbp.AssistsTextBox.text = assists.ToString();

            ScoreboardEntry entry;
            entry.clientId = clientId;
            entry.scoreboardRow = temp;
            entry.scoreboardProperties = sbp;

            redTeam.Add(entry);
        }
    }


    private ScoreboardEntry FindEntry(ulong clientId)
    {
        List<ScoreboardEntry> combined = blueTeam.Concat(redTeam).ToList();

        ScoreboardEntry entry = combined.Find(e => e.clientId == clientId);

        return entry;
    }

    public void WriteKillsToScoreboard(ulong shooterClientId, int kills)
    {
        ScoreboardEntry entry = FindEntry(shooterClientId);

        entry.scoreboardProperties.KillsTextBox.text = kills.ToString();
    }

    public void WriteDeathsToScoreBoard(ulong deadClientId, int deaths)
    {
        ScoreboardEntry entry = FindEntry(deadClientId);

        entry.scoreboardProperties.DeathsTextBox.text = deaths.ToString();
    }

    public void WriteAssistsToScoreBoard(ulong assistClientId, int assists)
    {
        ScoreboardEntry entry = FindEntry(assistClientId);

        entry.scoreboardProperties.AssistsTextBox.text = assists.ToString();
    }

    public void RemapScoreboardEntry(ulong oldClientId, ulong newClientId, Team team)
    {
        ScoreboardEntry entry = FindEntry(oldClientId);

        if(team == Team.BLUE)
        {
            blueTeam.Remove(entry);
            entry.clientId = newClientId;
            blueTeam.Add(entry);
        }
        else if(team == Team.RED)
        {
            redTeam.Remove(entry);
            entry.clientId = newClientId;
            redTeam.Add(entry);
        }

    }


    public void SendScoreboardInformationToEveryone()
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter[] npcs = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        for (int i = 0; i < npcs.Length; i++)
        {
            NetworkPlayerCharacter npc = npcs[i];
            CreateScoreboardElementWithStatsOwnerRpc(npc.OwnerClientId, npc.GetPlayerName().ToString(),
                npc.GetPlayerTeam(), npc.GetKills(), npc.GetDeaths(), npc.GetAssists(), RpcTarget.Everyone);
        }
    }


    

    [Rpc(SendTo.Server)]
    private void RequestScoreboardInformationServerRpc(ulong clientIdRequested)
    {
        NetworkPlayerCharacter[] npcs = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        for (int i = 0; i < npcs.Length; i++)
        {
            NetworkPlayerCharacter npc = npcs[i];
            CreateScoreboardElementWithStatsOwnerRpc(npc.OwnerClientId, npc.GetPlayerName().ToString(),
                npc.GetPlayerTeam(), npc.GetKills(), npc.GetDeaths(), npc.GetAssists(), RpcTarget.Single(clientIdRequested, RpcTargetUse.Temp));
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void CreateScoreboardElementWithStatsOwnerRpc(ulong clientId, string playerName, Team team, int kills, int deaths, int assists, RpcParams param)
    {
        CreatePlayerRowWithStats(clientId, playerName, team, kills, deaths, assists);
    }

}
