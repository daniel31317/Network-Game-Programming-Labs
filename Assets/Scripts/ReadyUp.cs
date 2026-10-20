using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReadyUp : MonoBehaviour
{
    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text buttonText;


    private bool ready = false;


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

        PlayerNetworkData player = FindLocalPlayerNetworkData();

        if (player != null)
        {
            player.ToggleReadyRpc();
        }
    }


    private PlayerNetworkData FindLocalPlayerNetworkData()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject player in players)
        {
            if (player.TryGetComponent<PlayerNetworkData>(out var networkData))
            {
                if (networkData.IsOwner)
                {
                    return networkData;
                }
            }
        }

        return null;
    }


}
