using UnityEngine;
using Unity.Netcode;
public class PlayerNetworkData : NetworkBehaviour
{

    public override void OnNetworkSpawn()
    {
        Debug.Log($"Player Spawned. Owner: {OwnerClientId}. IsOwner: {IsOwner}");
        
        
        
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
