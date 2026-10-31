using Unity.Netcode;
using UnityEngine;

public class Debuff : MonoBehaviour
{
    protected int debuffCompletion = 0;
    protected ulong shooterClientId;
    protected int debuffDamange = 50;


    public virtual void ApplyDebuff(ulong shooterClientId)
    {
        this.shooterClientId = shooterClientId;
    }


    protected NetworkPlayerCharacter FindShooter()
    {
        if(!NetworkManager.Singleton.ConnectedClients.TryGetValue(shooterClientId, out var client))
            return null;
        if (client.PlayerObject == null)
            return null;
        return client.PlayerObject.GetComponent<NetworkPlayerCharacter>();
    }
}
