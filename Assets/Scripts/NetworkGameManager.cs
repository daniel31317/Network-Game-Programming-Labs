using UnityEngine;
using Unity.Netcode;
using TMPro;
public class NetworkGameManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;

    [SerializeField] private Canvas menuCanvas;
    [SerializeField] private Canvas inGameCanvas;
    
    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }

    public void StartClient()
    {
        NetworkManager.Singleton.StartClient();
        menuCanvas.gameObject.SetActive(false);
        inGameCanvas.gameObject.SetActive(true);
    }

    public void StopConnection()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            menuCanvas.gameObject.SetActive(true);
            inGameCanvas.gameObject.SetActive(false);
        }
    }
    public string GetPlayerName()
    {
        return playerNameInput.text;
    }
}
