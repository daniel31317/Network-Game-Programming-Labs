using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Definitions;

public class LobbyPlayerState : NetworkBehaviour
{
    public NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>();
    public NetworkVariable<Team> CurrentTeam = new NetworkVariable<Team>();
    public NetworkVariable<Character> CharacterSelected = new NetworkVariable<Character>(Character.RANDOM);
    public NetworkVariable<bool> IsReady = new NetworkVariable<bool>(false);

    private string sessionId;

    private bool hasRebuiltCards = false;
  

    public override void OnNetworkSpawn()
    {
        if(IsServer)
        {
            if (SceneManager.GetActiveScene().name == "Game")
            {
                CurrentTeam.Value = Team.SPECTATOR;
            }
            else
            {
                CurrentTeam.Value = Team.BLUE;
            }

            sessionId = NetworkGameManager.instance.GetSessionIdForClient(OwnerClientId);
        }


        if (IsOwner && NetworkGameManager.instance != null)
        {
            FixedString64Bytes localName = NetworkGameManager.instance.GetPlayerName();

            if (string.IsNullOrEmpty(localName.ToString()))
                localName = $"Player {NetworkManager.Singleton.LocalClientId}";

            if (string.IsNullOrWhiteSpace(localName.ToString()))
                localName = $"Player {NetworkManager.Singleton.LocalClientId}";

            if (localName.Length > 16)
                localName = localName.Substring(0, 16);


            SetPlayerNameServerRpc(localName);
        }


        PlayerName.OnValueChanged += UpdatePlayerName;
        CurrentTeam.OnValueChanged += OnTeamChange;
    }

    private void Update()
    {
        if (!IsSpawned || hasRebuiltCards)
            return;

        if (LobbyManager.instance == null)
            return;

        LobbyManager.instance.RebuildLobbyCards();

        hasRebuiltCards = true;
    }


    private void UpdatePlayerName(FixedString64Bytes oldValue, FixedString64Bytes newValue)
    {
        if (LobbyManager.instance != null)
        {
            LobbyManager.instance.RebuildLobbyCards();
        }
    }
    private void OnTeamChange(Team oldValue, Team newValue)
    {
        if (LobbyManager.instance != null)
        {
            LobbyManager.instance.RebuildLobbyCards();
        }
    }


    [Rpc(SendTo.Server)]
    private void SetPlayerNameServerRpc(FixedString64Bytes name)
    {
        PlayerName.Value = name;
    }

    [Rpc(SendTo.Server)]
    public void RequestTeamChangeServerRpc(Team newTeam)
    {
        CurrentTeam.Value = newTeam;
    }


    [Rpc(SendTo.Server)]
    public void ToggleReadyServerRpc()
    {
        IsReady.Value = !IsReady.Value;

        SpawnerManager.instance.CheckAllReadyServerRpc();
    }


    [Rpc(SendTo.Server)]
    public void SetCharacterSelectedServerRpc(Character character)
    {
        CharacterSelected.Value = character;
    }


    public Team GetPlayerTeam()
    {
        return CurrentTeam.Value;
    }


    public override void OnNetworkDespawn()
    {
        CurrentTeam.OnValueChanged -= OnTeamChange;
        PlayerName.OnValueChanged -= UpdatePlayerName;
        if (LobbyManager.instance != null)
        {
            LobbyManager.instance.RebuildLobbyCards();
        }
    }


    public string GetSessionId()
    {
        return sessionId;
    }
}
