using TMPro;
using UnityEngine;

public class ChatMessage : MonoBehaviour
{
    [SerializeField] private TMP_Text chatTextField;

    public TMP_Text GetChatText()
    {
        return chatTextField;
    }
}
