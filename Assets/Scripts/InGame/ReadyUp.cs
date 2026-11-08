using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class ReadyUp : MonoBehaviour
{
    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text buttonText;


    private bool ready = false;

    public void Start()
    {
        readyButton.image.color = new Color32(255, 0, 0, 255);
        buttonText.text = "Not Ready";
    }


    public void ChangeReadyState()
    {
        ready = !ready;

        if(ready)
        {
            readyButton.image.color = new Color32(0, 255, 0, 255);
            buttonText.text = "Ready";
        }
        else
        {
            readyButton.image.color = new Color32(255, 0, 0, 255);
            buttonText.text = "Not Ready";
        }

        LobbyPlayerState player = FindLocalLobbyPlayerState();

        if (player != null)
        {
            player.ToggleReadyServerRpc();
        }
    }


    private LobbyPlayerState FindLocalLobbyPlayerState()
    {

        NetworkObject localPlayerObj = NetworkManager.Singleton.LocalClient?.PlayerObject;

        if (localPlayerObj != null)
        {
            if (localPlayerObj.TryGetComponent<LobbyPlayerState>(out LobbyPlayerState lps))
            {
                return lps;
            }
        }

        return null;
    }


}
