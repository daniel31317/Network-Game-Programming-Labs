using System.Collections;
using TMPro;
using UnityEngine;

public class LobbyCode : MonoBehaviour
{
    [SerializeField] private TMP_InputField lobbyCodeInput;

    private void Start()
    {
        StartCoroutine(GetLobbyCode());
    }

    private IEnumerator GetLobbyCode()
    {
        while(string.IsNullOrEmpty(NetworkGameManager.instance.GetLobbyCode())) 
        {
            yield return null;
        }
        lobbyCodeInput.text = NetworkGameManager.instance.GetLobbyCode();
    }

}
