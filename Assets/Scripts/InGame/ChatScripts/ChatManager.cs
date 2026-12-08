using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

public class ChatManager : NetworkBehaviour
{
    public static ChatManager instance;
    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    [SerializeField] private GameObject ChatMsgPrefab;
    [SerializeField] private Transform chatParent;

    [SerializeField] private TMP_InputField ChatInputField;

    private List<GameObject> chatHistory = new List<GameObject>();

    [SerializeField] private float scrollSpeed = 5000f;

    private bool isTyping = false;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
    }

    private enum CommandType
    {
        BAN,
        UNBAN,
        KICK,
        KILL,
        NOT_VALID
    }

    private struct CommandStrings
    {
        public string command;
        public string target;
    }

    private struct CommandDetails
    {
        public CommandType type;
        public ulong targetClientId;
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (!isTyping)
            {
                ChatInputField.interactable = true;
                ChatInputField.ActivateInputField();
                isTyping = true;
            }
            else
            {
                ChatInputField.text = "";
                ChatInputField.DeactivateInputField();
                EventSystem.current.SetSelectedGameObject(null);
                ChatInputField.interactable = false;
                isTyping = false;
            }
        }


        //scroll chat 
        if (chatHistory.Count == 0)
        {
            return;
        }

        float scrollDelta = -Input.mouseScrollDelta.y;

        chatParent.localPosition += new Vector3(0, scrollDelta * scrollSpeed * Time.deltaTime, 0);

        float upperLimit = 0f;

        for (int i = 0; i < chatHistory.Count; i++)
        {
            upperLimit += chatHistory[i].GetComponent<ChatMessage>().GetBackground().sizeDelta.y;
        }

        if (upperLimit >= 250f)
        {
            upperLimit -= 250f;
        }

        upperLimit = -upperLimit;

        if (chatParent.localPosition.y > 0)
        {
            chatParent.localPosition = Vector3.zero;
        }
        else if (chatParent.localPosition.y < upperLimit)
        {
            chatParent.localPosition = new Vector3(0, upperLimit, 0);
        }
    }


    public void SendChatMessage()
    {
        if (ChatMsgPrefab == null)
            return;

        if (ChatInputField == null)
            return;

        if (ChatInputField.text == "" || ChatInputField.text == null)
            return;

        bool hitEnter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        if (!hitEnter)
        {
            return;
        }

        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;


        //if its not a command message
        if (!IsCommandMessage())
        {
            FixedString64Bytes name = "";

            if (client.PlayerObject.TryGetComponent(out NetworkPlayerCharacter npc))
            {
                name = npc.GetPlayerName();
            }
            else if(client.PlayerObject.TryGetComponent(out LobbyPlayerState lps))
            {
                name = lps.GetPlayerName();
            }

            //request a achat message rpc 

            SendChatMessageServerRpc(ChatInputField.text, name, Color.white);

            ChatInputField.text = "";

            ChatInputField.DeactivateInputField();
        }
        else
        {
            //safegaurd so clients cant ban people
            if (!IsServer)
            {
                MessageFromServer("Server: Only Host can send commands", Color.white);
                return;
            }
            


            //get the command string and the target
            CommandStrings strings = GetCommandMessage();

            //from the strings get the client id and the type of command
            CommandDetails details = GetCommandDetials(strings);

            if (details.type == CommandType.NOT_VALID)
            {
                MessageFromServer("Server: Invalid Command - " + strings.command, Color.white);
                return;
            }


            HandleValidCommand(details, strings);
        }
    }


    private bool IsCommandMessage()
    {
        return ChatInputField.text[0] == '/';
    }

    private CommandStrings GetCommandMessage()
    {
        CommandStrings c = new CommandStrings();

        int lengthOfCommand = ChatInputField.text.Length;

        //cant have 0 length command
        if(lengthOfCommand <= 1)
            return c;

        bool gettingCommand = true;

        for(int i = 1; i < lengthOfCommand; i++)
        {
            if (gettingCommand)
            {
                if (ChatInputField.text[i] == ' ')
                {
                    gettingCommand = false;
                    continue;
                }
                c.command += ChatInputField.text[i];
            }
            else
            {
                c.target += ChatInputField.text[i];
            }
            
        }

        return c;
    }


    private CommandDetails GetCommandDetials(CommandStrings commandString)
    {
        CommandDetails details = new CommandDetails();

        details.type = CommandType.NOT_VALID;

        string command = commandString.command;

        if (string.Equals(command, "ban", StringComparison.OrdinalIgnoreCase))
        {
            details.type = CommandType.BAN;
        }
        else if (string.Equals(command, "unban", StringComparison.OrdinalIgnoreCase))
        {
            details.type = CommandType.UNBAN;
            details.targetClientId = ulong.MaxValue;
        }
        else if (string.Equals(command, "kick", StringComparison.OrdinalIgnoreCase))
        {
            details.type = CommandType.KICK;
        }
        else if (string.Equals(command, "kill", StringComparison.OrdinalIgnoreCase))
        {
            details.type = CommandType.KILL;
        }
        else if (string.Equals(command, "teleport", StringComparison.OrdinalIgnoreCase))
        {
            details.type = CommandType.KICK;
        }
        else
        {
            return details;
        }


        if (string.Equals(commandString.target, "everyone", StringComparison.OrdinalIgnoreCase))
        {
            details.targetClientId = ulong.MaxValue;

            return details;
        }


        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient netClient))
            {
                if (netClient.PlayerObject == null)
                    continue;

                NetworkPlayerCharacter npc = netClient.PlayerObject.GetComponent<NetworkPlayerCharacter>();

                if (npc != null)
                {
                    //compare player names regardless of upper or lower case
                    if (string.Equals(npc.GetPlayerName().ToString(), commandString.target, StringComparison.OrdinalIgnoreCase))
                    {
                        details.targetClientId = clientId;
                        break;
                    }
                }

                LobbyPlayerState lps = netClient.PlayerObject.GetComponent<LobbyPlayerState>();

                if (lps != null)
                {
                    if (string.Equals(lps.PlayerName.Value.ToString(), commandString.target, StringComparison.OrdinalIgnoreCase))
                    {
                        details.targetClientId = clientId;
                        break;
                    }
                }
            }    
            
        }


        return details;
    }


    private void HandleValidCommand(CommandDetails details, CommandStrings strings)
    {
        if (!IsServer)
            return;

        switch (details.type)
        {
            case CommandType.BAN:

                //cant ban host
                if (details.targetClientId == 0)
                {
                    return;
                }

                if (NetworkGameManager.instance != null)
                {
                    NetworkGameManager.instance.AddBannedPlayer(strings.target, details.targetClientId);
                }


                StartCoroutine(KickClientSafe(details.targetClientId));

                break;
            case CommandType.UNBAN:

                //cant unban host
                if (details.targetClientId == 0)
                {
                    return;
                }

                if (NetworkGameManager.instance != null)
                {
                    NetworkGameManager.instance.RemoveBannedPlayer(strings.target);
                }


                break;
            case CommandType.KICK:

                //cant kick host
                if (details.targetClientId == 0)
                {
                    return;
                }

                StartCoroutine(KickClientSafe(details.targetClientId));

                break;


            case CommandType.KILL:

                //kill everyone
                if (details.targetClientId == ulong.MaxValue)
                {
                    foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                    {
                        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient netClient))
                            continue;

                        if (!netClient.PlayerObject.TryGetComponent(out NetworkPlayerCharacter npc1))
                            continue;

                        npc1.TakeDamage(100000, NetworkObject);
                    }

                    return;
                }


                //kill client
                if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(details.targetClientId, out NetworkClient client))
                    return;

                if (!client.PlayerObject.TryGetComponent(out NetworkPlayerCharacter npc))
                    return;

                //kill player
                npc.TakeDamage(100000, NetworkObject);


                break;

            default: return;

        }
    }


    private IEnumerator KickClientSafe(ulong clientId)
    {
        if (!IsServer)
            yield break;

        //disconnect player but dont call shutdown yet
        if (DisconnectAndReconnectManager.instance != null)
        {
            DisconnectAndReconnectManager.instance.DisconnectPlayer(clientId, false);
        }

        //shut the client down before kicking
        ShutdownFromKickOwnerRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));

        //buffer time should be enoguh
        yield return new WaitForSeconds(1.5f);

        //kick client
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.ConnectedClients.ContainsKey(clientId))
        {
            NetworkManager.Singleton.DisconnectClient(clientId);
        }

    }




    [Rpc(SendTo.SpecifiedInParams)]
    private void ShutdownFromKickOwnerRpc(RpcParams param)
    {
        NetworkGameManager.instance.KickPlayerSessionSafeAsync();
    }






    [Rpc(SendTo.Server)]
    private void SendChatMessageServerRpc(string msg, FixedString64Bytes playerName, Color32 txtColour)
    {
        string formattedMsg = $"{playerName}: " + msg;

        RecieveChatMessageEveryoneRpc(formattedMsg, txtColour);   
    }

    public void SendDisconnectedMessage(FixedString64Bytes playerName, Color32 txtColour)
    {
        if (!IsServer)
            return;

        string formattedMsg = $"{playerName} has disconnected";

        RecieveChatMessageEveryoneRpc(formattedMsg, txtColour);
    }

    public void SendReconnectedMessage(FixedString64Bytes playerName, Color32 txtColour)
    {
        if (!IsServer)
            return;

        string formattedMsg = $"{playerName} has reconnected";

        RecieveChatMessageEveryoneRpc(formattedMsg, txtColour);
    }

    public void SendPlayerKillMessage(FixedString64Bytes shooterName, FixedString64Bytes deadPlayerName, Color32 txtColour)
    {
        if (!IsServer)
            return;

        string formattedMsg = $"{shooterName} has killed {deadPlayerName}";

        RecieveChatMessageEveryoneRpc(formattedMsg, txtColour);
    }


    private void MessageFromServer(string formattedMsg, Color32 txtColour)
    {
        GameObject chatMsgObj = Instantiate(ChatMsgPrefab);

        chatMsgObj.transform.SetParent(chatParent);
        chatMsgObj.transform.localScale = Vector3.one;

        ChatMessage msg = chatMsgObj.GetComponent<ChatMessage>();

        TMP_Text myTextMeshPro = msg.GetChatText();

        myTextMeshPro.text = formattedMsg;

        myTextMeshPro.color = (Color)txtColour;

        myTextMeshPro.ForceMeshUpdate(forceTextReparsing: true);

        int totalLines = myTextMeshPro.textInfo.lineCount;

        msg.GetBackground().sizeDelta = new Vector2(msg.GetBackground().sizeDelta.x, (totalLines + 1) * 25);

        chatHistory.Add(chatMsgObj);

        UpdateChatPositions(totalLines);
    }



    [Rpc(SendTo.Everyone)]
    private void RecieveChatMessageEveryoneRpc(string formattedMsg, Color32 txtColour)
    {
        GameObject chatMsgObj = Instantiate(ChatMsgPrefab);

        chatMsgObj.transform.SetParent(chatParent);
        chatMsgObj.transform.localScale = Vector3.one;

        ChatMessage msg = chatMsgObj.GetComponent<ChatMessage>();

        TMP_Text myTextMeshPro = msg.GetChatText();

        myTextMeshPro.text = formattedMsg;

        myTextMeshPro.color = (Color)txtColour;

        myTextMeshPro.ForceMeshUpdate(forceTextReparsing: true);

        int totalLines = myTextMeshPro.textInfo.lineCount;

        msg.GetBackground().sizeDelta = new Vector2(msg.GetBackground().sizeDelta.x, (totalLines + 1) * 25);

        chatHistory.Add(chatMsgObj);

        UpdateChatPositions(totalLines);
    }





    private void UpdateChatPositions(int numberOfLines)
    {
        Vector3 startPos = new Vector3(0, -100 + ((numberOfLines - 1) * 12.5f), 0);   

        for (int i = chatHistory.Count - 1; i >= 0; i--)
        {
            chatHistory[i].transform.localPosition = startPos;
            if(i - 1 >= 0)
            {
                ChatMessage msg = chatHistory[i].GetComponent<ChatMessage>();
                ChatMessage msgNew = chatHistory[i - 1].GetComponent<ChatMessage>();

                float backgroudnHeight = msg.GetBackground().sizeDelta.y;
                float backgroudnHeightNew = msgNew.GetBackground().sizeDelta.y;

                startPos.y += (backgroudnHeight / 2 + backgroudnHeightNew / 2);
            }
        }
    }



    public void OnChatInputFieldSelected()
    {
        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;
        if (client.PlayerObject == null)
            return;

        if(client.PlayerObject.TryGetComponent(out NetworkPlayerCharacter npc))
        {
            npc.UpdateTypingStatus(true);
        }
        else
        {
            Spectator spec = FindFirstObjectByType<Spectator>();
            spec.IsTyping = true;
        }
        
    }

    public void OnChatInputFieldDeselected()
    {
        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;
        if (client.PlayerObject == null)
            return;

        if (client.PlayerObject.TryGetComponent(out NetworkPlayerCharacter npc))
        {
            npc.UpdateTypingStatus(false);
        }
        else
        {
            Spectator spec = FindFirstObjectByType<Spectator>();
            spec.IsTyping = false;
        }
    }

}
