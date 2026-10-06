using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class ChatManager : NetworkBehaviour
{
    [SerializeField] private GameObject ChatMsgPrefab;
    [SerializeField] private Transform chatParent;

    [SerializeField] private TMP_InputField ChatInputField;


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
    }

    public void SendChatMessage()
    {
        if (ChatMsgPrefab == null)
            return;

        if (ChatInputField == null)
            return;

        if (ChatInputField.text == "" || ChatInputField.text == null)
            return;

        ulong localPlayerId = NetworkManager.Singleton.LocalClientId;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(localPlayerId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;


        FixedString64Bytes name = client.PlayerObject.GetComponent<PlayerNetworkData>().PlayerName.Value;

        SendChatMessageRpc(ChatInputField.text, name);

        ChatInputField.text = "";

        ChatInputField.DeactivateInputField();

        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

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
        chatMsgObj.transform.localPosition = new Vector3(0, -95, 0);
        chatMsgObj.transform.localScale = Vector3.one;

        ChatMessage msg = chatMsgObj.GetComponent<ChatMessage>();

        msg.GetChatText().text = formattedMsg;
    }

}
