using UnityEngine;

public class Host : MonoBehaviour
{
    public void HostButtonClicked()
    {
        NetworkGameManager.instance.StartHostAsync();
    }
}
 