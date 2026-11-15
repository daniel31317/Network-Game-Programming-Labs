using UnityEngine;

public class Disconnect : MonoBehaviour
{
    public void DisconnectButtonPressed()
    {
        NetworkGameManager.instance.StopConnection();
    }
}
