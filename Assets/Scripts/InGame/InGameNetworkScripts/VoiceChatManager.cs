using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using Unity.Netcode;

public class VoiceChatManager : NetworkBehaviour
{

    private bool isMuted = false;
    private bool isDeafened = false;


    //from https://docs.unity.com/en-us/vivox-unity/vivox-unity-first-steps

    public override async void OnNetworkSpawn()
    {
        await InitializeAsync();
        await LoginToVivoxAsync();
        await JoinEchoChannelAsync();
    }

    private async Task InitializeAsync()
    {
        await UnityServices.InitializeAsync();
        await AuthenticationService.Instance.SignInAnonymouslyAsync();

        await VivoxService.Instance.InitializeAsync();
    }



    private async Task LoginToVivoxAsync()
    {
        LoginOptions options = new LoginOptions();

        NetworkObject playerObj = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (playerObj && playerObj.GetComponent<NetworkPlayerCharacter>())
        {
            options.DisplayName = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<NetworkPlayerCharacter>().GetPlayerName().ToString();
        }

        await VivoxService.Instance.LoginAsync(options);
    }


    private async Task JoinEchoChannelAsync()
    {
        string channelToJoin = "Lobby";
        await VivoxService.Instance.JoinEchoChannelAsync(channelToJoin, ChatCapability.AudioOnly);
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMute();
        }
    }

    private void ToggleMute()
    {
        isMuted = !isMuted;

        if (isMuted)
        {
            VivoxService.Instance.MuteInputDevice();
            Debug.Log("Muted");
        }
        else
        {
            VivoxService.Instance.UnmuteInputDevice();
            Debug.Log("Unmuted");
        }
    }

    private async Task LeaveEchoChannelAsync()
    {
        string channelToLeave = "Lobby";
        await VivoxService.Instance.LeaveChannelAsync(channelToLeave);
    }

    private async Task LogoutOfVivoxAsync()
    {
        await VivoxService.Instance.LogoutAsync();
    }

    public override async void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            await LeaveEchoChannelAsync();
            await LogoutOfVivoxAsync();
        }
    }

}
