using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class TransformFollowMouseWorldPos : NetworkBehaviour
{

    [Rpc(SendTo.Server)]
    public void SetTransformPositionRpc(Vector3 mousePosition)
    {
        //Vector3 mouseScreenPos = Input.mousePosition;

        mousePosition.z = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePosition);
        mouseWorldPos.z = 0f;
        transform.position = mouseWorldPos;
    }


   
    



}
