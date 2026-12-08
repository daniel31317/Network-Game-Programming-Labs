using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using Unity.Services.Vivox;
using UnityEngine;
using static Definitions;

public class VoiceChatManager : MonoBehaviour
{
    public static VoiceChatManager instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private List<VoiceChatChannel> channelJoinRequests = new List<VoiceChatChannel>();
    private bool isMuted = false;
    private bool switchingChannel = false;
    private bool disconnecting = false;
    private bool disconnected = true;


    private string currentChannelId;
    private VoiceChatChannel currentChannel;



    //from https://docs.unity.com/en-us/vivox-unity/vivox-unity-first-steps




    public async Task LoginToVivoxAsync()
    {
        //login to vivox 
        if (!VivoxService.Instance.IsLoggedIn)
        {
            await VivoxService.Instance.InitializeAsync();
        }

        LoginOptions options = new LoginOptions();

        NetworkObject playerObj = NetworkManager.Singleton.LocalClient.PlayerObject;

        if (playerObj && playerObj.GetComponent<NetworkPlayerCharacter>())
        {
            options.DisplayName = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<NetworkPlayerCharacter>().GetPlayerName().ToString();
        }

        await VivoxService.Instance.LoginAsync(options);
    }


    private async Task JoinGroupChannelAsync(VoiceChatChannel channel, string channelToJoin)
    {
        //joins a channel
        if(!VivoxService.Instance.ActiveChannels.ContainsKey(channelToJoin))
        { 
            await VivoxService.Instance.JoinGroupChannelAsync(channelToJoin, ChatCapability.AudioOnly);
        }
        disconnected = false;
        currentChannelId = channelToJoin;
        currentChannel = channel;
        Debug.Log("Joined Group Channel: " + channelToJoin);
    }


    private async Task SwitchGroupChannelAsync(VoiceChatChannel channel, string channelToSwitchTo)
    {
        //ignore if disconnecting or chanel is channel we are already in
        if (currentChannelId == channelToSwitchTo || disconnecting)
            return;

        //if we are already switching a channel add it to requests
        if(switchingChannel)
        {
            channelJoinRequests.Add(channel);
            return;
        }

        switchingChannel = true;

        try
        { 
            //leave all channles
            await LeaveAllChannelAsync();       
            await JoinGroupChannelAsync(channel, channelToSwitchTo);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            switchingChannel = false;
        }


        currentChannelId = channelToSwitchTo;
    }

    public async void SwitchChannelSafe(VoiceChatChannel channel)
    {
        try
        {
            //add current session info to the name so that channels are unique to session
            if(channel == VoiceChatChannel.None)
                return;

            string channelToSwitchTo = "Lobby";

            if(channel == VoiceChatChannel.Blue)
            {
                channelToSwitchTo = "BlueTeam";
            }
            else if(channel == VoiceChatChannel.Red)
            {
                channelToSwitchTo = "RedTeam";
            }


            ISession currentSession = NetworkGameManager.instance.GetCurrentSession();
            if (currentSession == null)
                return;

            channelToSwitchTo += currentSession.Id;
            await SwitchGroupChannelAsync(channel, channelToSwitchTo);
        }
        catch(Exception e)
        {
            Debug.LogException(e);
        }
    }

    //disconnects from all channels
    private async Task LeaveAllChannelAsync()
    {
        if (VivoxService.Instance.ActiveChannels.Count > 0)
        {
            await VivoxService.Instance.LeaveAllChannelsAsync();
        }
    }


    private void Update()
    {
        if(VivoxService.Instance == null)
            return;

        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleMute();
        }


        //if we finished switching channel but still ahve requests switch aggain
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
            //leave all channels on disconnect and logout
            if (VivoxService.Instance != null && VivoxService.Instance.IsLoggedIn)
            {
                await LeaveAllChannelAsync();

                if(logout)
                {
                    await LogoutOfVivoxAsync();
                }
                
                Debug.Log("Disconnected from: " + currentChannelId);

                currentChannelId = null;
                currentChannel = VoiceChatChannel.None;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            //not disconnecting any more
            disconnecting = false;
        }
    }

    private async void OnApplicationQuit()
    {
        await DisconnectFromVoiceChatAsync(true);
    }

    public VoiceChatChannel GetCurrentVoiceChatChannel()
    {
        return currentChannel;
    }

    public bool GetLoggedIn()
    {
        return VivoxService.Instance.IsLoggedIn;
    }

}
