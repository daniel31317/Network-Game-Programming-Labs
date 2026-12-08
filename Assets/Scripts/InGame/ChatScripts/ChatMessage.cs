using TMPro;
using UnityEngine;

public class ChatMessage : MonoBehaviour
{
    [SerializeField] private TMP_Text chatTextField;
    [SerializeField] private RectTransform background;

    public TMP_Text GetChatText()
    {
        return chatTextField;
    }
    public RectTransform GetBackground()
    {
        return background; 
    }
}
