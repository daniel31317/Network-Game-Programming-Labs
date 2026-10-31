using System;
using Unity.Netcode;
using UnityEngine;

public class MinaOneAbility : NetworkBehaviour
{
    private ulong shooterClientId;

    [SerializeField] private float abilityLifetime = 1f;
    [SerializeField] private int abilityDamage = 100;


    public void Initialise(ulong clientId)
    {
        if (!IsServer)
            return;
        shooterClientId = clientId;
    }

    private void OnTriggerEnter2D(Collider2D collision)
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


    private void Update()
    {
        if (!IsServer)
            return;
        abilityLifetime -= Time.deltaTime;
        if(abilityLifetime <= 0)
        {
            NetworkObject.Despawn();
        }
    }


    private NetworkPlayerCharacter FindShooter()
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
}
