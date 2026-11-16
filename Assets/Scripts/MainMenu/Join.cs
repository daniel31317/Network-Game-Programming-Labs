using UnityEngine;

public class Join : MonoBehaviour
{
    public void JoinButtonPressed()
    {
        NetworkGameManager.instance.StartClient();
    }
}
