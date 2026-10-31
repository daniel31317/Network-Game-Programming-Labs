using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class LobbyPlayer : NetworkBehaviour
{
    [SerializeField] private TMP_Text nameText;
    
    public void SetName(string name)
    {
        nameText.text = name;
    }
}
