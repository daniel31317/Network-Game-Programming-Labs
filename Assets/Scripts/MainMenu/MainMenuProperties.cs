using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuProperties : MonoBehaviour
{
    [SerializeField] public TMP_InputField playerNameInput;
    [SerializeField] public TMP_InputField lobbyCodeInput;
    [SerializeField] public TMP_InputField lobbyNameInput;
    [SerializeField] public GameObject joiningScreen;
    [SerializeField] public GameObject creatingScreen;
    [SerializeField] public Toggle privateLobbyToggle;
}
 