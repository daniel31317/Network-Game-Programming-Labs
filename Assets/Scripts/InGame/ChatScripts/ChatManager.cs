using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;

public class ChatManager : NetworkBehaviour
{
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

        if (chatHistory.Count == 0)
        {
            return;
        }

        float scrollDelta = -Input.mouseScrollDelta.y;

        chatParent.localPosition += new Vector3(0, scrollDelta * scrollSpeed * Time.deltaTime, 0);

        float upperLimit = 0f;

        for (int i = 0 ; i < chatHistory.Count; i++)
        {
            upperLimit += chatHistory[i].GetComponent<ChatMessage>().GetBackground().sizeDelta.y;
        }

        if(upperLimit >= 250f)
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
            ChatInputField.text = "";
            return;
        }

        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;

        NetworkPlayerCharacter netpc = client.PlayerObject.GetComponent<NetworkPlayerCharacter>();
    
        FixedString64Bytes name = netpc.GetPlayerName();

        SendChatMessageServerRpc(ChatInputField.text, name, Color.white);

        ChatInputField.text = "";

        ChatInputField.DeactivateInputField();


        

    }


    [Rpc(SendTo.Server)]
    private void SendChatMessageServerRpc(string msg, FixedString64Bytes playerName, Color32 txtColour)
    {
        string formattedMsg = $"{playerName}: " + msg;

        RecieveChatMessageEveryoneRpc(formattedMsg, txtColour);   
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
        NetworkPlayerCharacter netpc = client.PlayerObject.GetComponent<NetworkPlayerCharacter>();
        netpc.UpdateTypingStatus(true);
    }

    public void OnChatInputFieldDeselected()
    {
        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;
        if (client.PlayerObject == null)
            return;
        NetworkPlayerCharacter netpc = client.PlayerObject.GetComponent<NetworkPlayerCharacter>();
        netpc.UpdateTypingStatus(false);
    }

}
