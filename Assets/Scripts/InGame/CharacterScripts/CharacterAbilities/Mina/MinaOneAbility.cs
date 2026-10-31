using UnityEngine;

public class MinaOneAbility : MonoBehaviour
{
    public NetworkPlayerCharacter shooter;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
        {
            npc.TakeDamage(100, shooter);
        }
    }
}
