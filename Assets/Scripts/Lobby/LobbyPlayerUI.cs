using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class LobbyPlayer : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Image readyStatus;
    
    public void SetName(string name)
    {
        nameText.text = name;
    }

    public void SetReadyStatus(bool isReady)
    { 
        readyStatus.color = isReady ? Color.limeGreen : Color.red;
    }

    public void ShowReadyStatus(bool show)
    {
        readyStatus.enabled = show;
    }
}
