using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Definitions;

public class ScoreboardManager : MonoBehaviour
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



}
