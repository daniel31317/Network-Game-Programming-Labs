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

        //stop player object form disappearing
        if (playerObj.TryGetComponent<NetworkObject>(out NetworkObject no))
        {
            no.DontDestroyWithOwner = true;
            no.RemoveOwnership();
        }

        if(playerObj.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
        {
            npc.SetDisconnectedStatus(true);
        }

        //freeze rigidbody so you cant play football with them
        if (playerObj.TryGetComponent<Rigidbody2D>(out Rigidbody2D rb2d))
        {
            rb2d.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        NetworkManager.Singleton.DisconnectClient(clientId);
    }


    [Rpc(SendTo.Server)]
    public void RequestDisconnectServerRpc(ulong clientId)
    {
        DisconnectPlayer(clientId);
    }




}
