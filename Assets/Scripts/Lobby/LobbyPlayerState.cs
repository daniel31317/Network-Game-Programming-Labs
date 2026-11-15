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
    public NetworkVariable<bool> IsLateJoiner = new NetworkVariable<bool>(false);
  

    public override void OnNetworkSpawn()
    {
        if(IsServer)
        {
            if (SceneManager.GetActiveScene().name == "Game")
            {
                Debug.Log("Ran");
                CurrentTeam.Value = Team.SPECTATOR;
                SpawnerManager.instance.CreateSpectatorOwnerRpc(RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
            }
            else
            {
                CurrentTeam.Value = Team.BLUE;
            }
        }


        if (IsOwner && NetworkGameManager.instance != null)
        {
            NetworkGameManager.instance.AssignInitialPlayerName();
            FixedString64Bytes localName = NetworkGameManager.instance.GetPlayerName();
            SetPlayerNameServerRpc(localName);
        }


        PlayerName.OnValueChanged += UpdatePlayerName;
        CurrentTeam.OnValueChanged += OnTeamChange;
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



    public override void OnNetworkDespawn()
    {
        CurrentTeam.OnValueChanged -= OnTeamChange;
        PlayerName.OnValueChanged -= UpdatePlayerName;
        if (LobbyManager.instance != null)
        {
            LobbyManager.instance.RebuildLobbyCards();
        }
    }
}
