using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DisconnectAndReconnectManager : NetworkBehaviour
{
    public static DisconnectAndReconnectManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    private void DisconnectPlayer(ulong clientId)
    {
        if (!IsServer)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var clientLeaving))
            return;

        GameObject playerObj = clientLeaving.PlayerObject.gameObject;
        NetworkObject netObj = playerObj.GetComponent<NetworkObject>();

        //stop player object form disappearing
        netObj.DontDestroyWithOwner = true;
        netObj.RemoveOwnership();

        NetworkManager.Singleton.DisconnectClient(clientId);
        SceneManager.LoadScene("MainMenu");
    }


    [Rpc(SendTo.Server)]
    public void RequestDisconnectServerRpc(ulong clientId)
    {
        DisconnectPlayer(clientId);
    }




}
