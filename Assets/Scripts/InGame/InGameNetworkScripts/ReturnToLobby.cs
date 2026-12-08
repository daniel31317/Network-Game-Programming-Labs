using Unity.Netcode;
using UnityEngine;

public class ReturnToLobby : MonoBehaviour
{

    public void ReturnToLobbyButtonClick()
    {
        GameWinDetection.instance.ReturnToLobby();
    }
}
 