using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class ReadyUp : MonoBehaviour
{
    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private string readyButtonText;
    [SerializeField] private string notReadyButtonText;
    [SerializeField] private bool IsCharacterSelectReadyUp;


    private bool ready = false;

    public void Start()
    {
        readyButton.image.color = new Color32(255, 0, 0, 255);
        buttonText.text = notReadyButtonText;
    }



    public void SetReadyStateLobbyOnly(bool val)
    {
        ready = val;

        if (ready)
        {
            readyButton.image.color = new Color32(0, 255, 0, 255);
            buttonText.text = readyButtonText;
        }
        else
        {
            readyButton.image.color = new Color32(255, 0, 0, 255);
            buttonText.text = notReadyButtonText;
        }


        if (IsCharacterSelectReadyUp)
        {
            LobbyPlayerState player = FindLocalLobbyPlayer();

            if (player != null)
            {
                player.RequestchangeInReadyStatusServerRpc(val);
            }
        }
    }



    public void ChangeReadyState()
    {
        ready = !ready;

        if(ready)
        {
            readyButton.image.color = new Color32(0, 255, 0, 255);
            buttonText.text = readyButtonText;
        }
        else 
        {
            readyButton.image.color = new Color32(255, 0, 0, 255);
            buttonText.text = notReadyButtonText;
        }


        if(IsCharacterSelectReadyUp)
        {
            LobbyPlayerState player = FindLocalLobbyPlayer();

            if (player != null)
            {
                player.ToggleReadyServerRpc();
            }
        }
        else
        {
            NetworkPlayerCharacter player = FindLocalNetworkPlayerCharacter();

            if (player != null)
            {
                player.ToggleReadyServerRpc();
            }
        }

    }


    private LobbyPlayerState FindLocalLobbyPlayer()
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


    private NetworkPlayerCharacter FindLocalNetworkPlayerCharacter()
    {

        NetworkObject localPlayerObj = NetworkManager.Singleton.LocalClient?.PlayerObject;

        if (localPlayerObj != null)
        {
            if (localPlayerObj.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
            {
                return npc;
            }
        }

        return null;
    }


}
