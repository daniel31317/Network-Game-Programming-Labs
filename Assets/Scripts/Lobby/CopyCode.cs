using UnityEngine;

public class CopyCode : MonoBehaviour
{
    public void CopyLobbyCode()
    {
        GUIUtility.systemCopyBuffer = NetworkGameManager.instance.GetLobbyCode();
    }
}
 