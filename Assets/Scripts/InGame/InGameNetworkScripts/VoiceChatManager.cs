using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using Unity.Netcode;

public class VoiceChatManager : MonoBehaviour
{

    public static VoiceChatManager instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    private bool isMuted = false;
    private bool switchingChannel = false;

    private string currentChannel;



    //from https://docs.unity.com/en-us/vivox-unity/vivox-unity-first-steps
    private async void Start()
    {
        await InitializeAsync();
        await LoginToVivoxAsync();
        await SwitchGroupChannelAsync("Lobby");
    }

    private async Task InitializeAsync()
    {
        //if they leave the lobby
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        if (!VivoxService.Instance.IsLoggedIn)
        {
            await VivoxService.Instance.InitializeAsync();
        }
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


    private async Task JoinGroupChannelAsync(string channelToJoin)
    {
        currentChannel = channelToJoin;
        await VivoxService.Instance.JoinGroupChannelAsync(channelToJoin, ChatCapability.AudioOnly);

        Debug.Log("Joined Group Channel: " + channelToJoin);
    }

    private async Task SwitchGroupChannelAsync(string channelToSwitchTo)
    {
        if (currentChannel == channelToSwitchTo || switchingChannel)
            return;

        switchingChannel = true;

        try
        {
            if(!string.IsNullOrEmpty(currentChannel))
            {
                await LeaveEchoChannelAsync(currentChannel);
            }
            await JoinGroupChannelAsync(channelToSwitchTo);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            switchingChannel = false;
        }


        currentChannel = channelToSwitchTo;
    }

    public async void SwitchChannelSafe(string channelToSwitchTo)
    {
        try
        {
            await SwitchGroupChannelAsync(channelToSwitchTo);
        }
        catch(Exception e)
        {
            Debug.LogException(e);
        }
    }

    private async Task LeaveEchoChannelAsync(string channelToLeave)
    {
        await VivoxService.Instance.LeaveChannelAsync(channelToLeave);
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

    private async Task LogoutOfVivoxAsync()
    {
        await VivoxService.Instance.LogoutAsync();
    }


    public async Task DisconnectFromVoiceChatAsync()
    {
        try
        {
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn)
            {
                await LeaveEchoChannelAsync(currentChannel);
                await LogoutOfVivoxAsync();
                Debug.Log("Disconnected from: " + currentChannel);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private async void OnApplicationQuit()
    {
        await DisconnectFromVoiceChatAsync();
    }

}
