using Unity.Netcode;
using UnityEngine;

public class KeepThisNetworkManager : MonoBehaviour
{
    private void Awake()
    {
        //this just keeps the netowrk maanger and destroys any new ones os on disconnect and rehost duplcaites arent made
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.gameObject != this.gameObject)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }
}
 