using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Vivox;
using Unity.Netcode;
using NUnit.Framework;
using System.Collections.Generic;

public class VoiceChatManager : MonoBehaviour
{

    public static VoiceChatManager instance;

    private async void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        await InitializeAsync();
        await LoginToVivoxAsync();
    }

    private List<string> channelJoinRequests = new List<string>();
    private bool isMuted = false;
    private bool switchingChannel = false;
    private bool disconnecting = false;
    private bool disconnected = true;


    private string currentChannel;



    //from https://docs.unity.com/en-us/vivox-unity/vivox-unity-first-steps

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
        if(!VivoxService.Instance.ActiveChannels.ContainsKey(channelToJoin))
        {
            await VivoxService.Instance.JoinGroupChannelAsync(channelToJoin, ChatCapability.AudioOnly);
        }
        disconnected = false;
        currentChannel = channelToJoin;
        Debug.Log("Joined Group Channel: " + channelToJoin);
    }


    private async Task SwitchGroupChannelAsync(string channelToSwitchTo)
    {
        if (currentChannel == channelToSwitchTo || disconnecting)
            return;

        if(switchingChannel)
        {
            channelJoinRequests.Add(channelToSwitchTo);
            return;
        }

        switchingChannel = true;

        try
        { 
            await LeaveAllChannelAsync();       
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


    private async Task LeaveAllChannelAsync()
    {
        if (VivoxService.Instance.ActiveChannels.Count > 0)
        {
            await VivoxService.Instance.LeaveAllChannelsAsync();
        }
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMute();
        }

        if(!switchingChannel && channelJoinRequests.Count > 0)
        {
            SwitchChannelSafe(channelJoinRequests[0]);
            channelJoinRequests.RemoveAt(0);
        }


        if (disconnected && !disconnecting && VivoxService.Instance.ActiveChannels.Count > 0)
        {
            DisconnectFromVoiceChatSafe();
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

    public async void DisconnectFromVoiceChatSafe()
    {
        try
        {
            await DisconnectFromVoiceChatAsync(false);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public async Task DisconnectFromVoiceChatAsync(bool logout)
    {
        disconnecting = true;

        try
        {
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn)
            {
                await LeaveAllChannelAsync();

                if(logout)
                {
                    await LogoutOfVivoxAsync();
                }
                
                Debug.Log("Disconnected from: " + currentChannel);

                currentChannel = null;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            disconnecting = false;
        }
    }

    private async void OnApplicationQuit()
    {
        await DisconnectFromVoiceChatAsync(true);
    }

}
