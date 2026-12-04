using UnityEngine;

public class Disconnect : MonoBehaviour
{
    public void DisconnectButtonPressed()
    {
        if (VoiceChatManager.instance != null)
        {
            VoiceChatManager.instance.DisconnectFromVoiceChatSafe();
            Destroy(VoiceChatManager.instance.gameObject);
            Destroy(VoiceChatManager.instance);
        }


        if (NetworkGameManager.instance != null)
        {
            NetworkGameManager.instance.StopConnection();
        }
    }
}
