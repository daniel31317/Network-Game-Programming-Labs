using TMPro;
using UnityEngine;

public class LobbyPlayer : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;


    public void SetName(string name)
    {
        nameText.text = name;
    }
}
