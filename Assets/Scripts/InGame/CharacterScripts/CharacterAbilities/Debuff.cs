using Unity.Netcode;
using UnityEngine;


public class Debuff : MonoBehaviour
{
    //Note: Debuffs are only applied on server hence no server checks for now

    protected int debuffCompletion = 0;
    protected float debuffAliveTime = 0;
    protected float debuffRemoveTime = 0;
    protected ulong shooterClientId;



    public virtual void ApplyDebuff(ulong shooterClientId)
    {
        this.shooterClientId = shooterClientId;
        debuffRemoveTime = Time.time + debuffAliveTime;
    }

    protected virtual void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (Time.time >= debuffRemoveTime)
        {
            DebuffFinished();
            Destroy(this); 
        }
    }


    protected virtual void DebuffFinished()
    {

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
