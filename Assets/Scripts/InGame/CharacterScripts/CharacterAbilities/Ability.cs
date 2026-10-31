using System;
using Unity.Netcode;
using UnityEngine;

public class Ability : NetworkBehaviour
{
    protected ulong shooterClientId;

    [SerializeField] protected float abilityLifetime = 1f;
    [SerializeField] protected int abilityDamage = 100;
    [SerializeField] protected float abilityRange = 5f;


    [Rpc(SendTo.Server)]
    public virtual void InitialiseAbilityRpc(ulong clientId)
    {
        shooterClientId = clientId;
        UseAbility();
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;
        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                NetworkPlayerCharacter shooter = FindShooter();

                target.TakeDamage(abilityDamage, shooter);
            }
        }
    }


    protected virtual void Update()
    {
        if (!IsServer)
            return;

        abilityLifetime -= Time.deltaTime;
        if(abilityLifetime <= 0)
        {
            NetworkObject.Despawn();
        }
    }


    protected virtual NetworkPlayerCharacter FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(
        shooterClientId,
        out NetworkClient client))
            return null;
        if (client.PlayerObject == null)
            return null;
        return client.PlayerObject
        .GetComponent<NetworkPlayerCharacter>();
    }


    protected virtual void UseAbility()
    {

    }

    public float GetAbilityLifetime()
    {
        return abilityLifetime;
    }

}
