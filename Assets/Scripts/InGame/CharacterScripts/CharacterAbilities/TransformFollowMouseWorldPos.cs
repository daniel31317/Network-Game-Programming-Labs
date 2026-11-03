using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class TransformFollowMouseWorldPos : NetworkBehaviour
{

    [Rpc(SendTo.Server)]
    public void SetTransformPositionRpc(Vector3 targetWorldPos)
    {
        transform.position = targetWorldPos;
    }


    [Rpc(SendTo.Server)]
    public void RequestDespawnRpc()
    {
        GetComponent<NetworkObject>().Despawn(); 
    }

   
    



}
