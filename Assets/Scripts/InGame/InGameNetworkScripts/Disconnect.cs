using UnityEngine;

public class Disconnect : MonoBehaviour
{
    public async void DisconnectButtonPressed()
    {
        if (VoiceChatManager.instance != null)
        {
            await VoiceChatManager.instance.DisconnectFromVoiceChatAsync();
        }

        Destroy(VoiceChatManager.instance.gameObject);
        Destroy(VoiceChatManager.instance);

        if (NetworkGameManager.instance != null)
        {
            NetworkGameManager.instance.StopConnection();
        }
    }
}
