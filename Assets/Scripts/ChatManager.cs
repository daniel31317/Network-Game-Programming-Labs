using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class ChatManager : NetworkBehaviour
{
    [SerializeField] private GameObject ChatMsgPrefab;
    [SerializeField] private Transform chatParent;

    [SerializeField] private TMP_InputField ChatInputField;

    private List<GameObject> chatHistory = new List<GameObject>();

    [SerializeField] private float scrollSpeed = 50f;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            if (!ChatInputField.isFocused)
            {
                ChatInputField.ActivateInputField();
            }
            else
            {
                if (string.IsNullOrEmpty(ChatInputField.text))
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                }
            }
        }


        if(chatHistory.Count > 5)
        {
            float scrollDelta = Input.mouseScrollDelta.y;

            chatParent.localPosition += new Vector3(0, scrollDelta * scrollSpeed * Time.deltaTime, 0);

            int extraBoxes = chatHistory.Count - 5;

            float upperLimit = -extraBoxes * 50;

            if (chatParent.localPosition.y > 0)
            {
                chatParent.localPosition = Vector3.zero;
            }
            else if (chatParent.localPosition.y < upperLimit)
            {
                chatParent.localPosition = new Vector3(0, upperLimit, 0);
            }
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
            ChatInputField.text = "";
            return;
        }

        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;


        FixedString64Bytes name = client.PlayerObject.GetComponent<PlayerNetworkData>().PlayerName.Value;

        SendChatMessageRpc(ChatInputField.text, name);

        ChatInputField.text = "";

        ChatInputField.DeactivateInputField();

    }


    [Rpc(SendTo.Server)]
    private void SendChatMessageRpc(string msg, FixedString64Bytes playerName)
    {
        string formattedMsg = $"{playerName}: " + msg;

        RecieveChatMessageClientRpc(formattedMsg);   
    }


    [Rpc(SendTo.Everyone)]
    private void RecieveChatMessageClientRpc(string formattedMsg)
    {
        GameObject chatMsgObj = Instantiate(ChatMsgPrefab);

        chatMsgObj.transform.SetParent(chatParent);
        chatMsgObj.transform.localScale = Vector3.one;

        ChatMessage msg = chatMsgObj.GetComponent<ChatMessage>();

        msg.GetChatText().text = formattedMsg;

        chatHistory.Add(chatMsgObj);

        UpdateChatPositions();
    }


    private void UpdateChatPositions()
    {
        Vector3 startPos = new Vector3(0, -100, 0);   

        for (int i = chatHistory.Count - 1; i >= 0; i--)
        {
            chatHistory[i].transform.localPosition = startPos;
            startPos.y += 50;
        }
    }

}
