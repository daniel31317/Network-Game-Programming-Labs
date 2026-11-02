using System;
using Unity.Netcode;
using UnityEngine;

public class Ability : NetworkBehaviour
{
    protected ulong shooterClientId;
    protected NetworkPlayerCharacter shooter;

    [SerializeField] protected float abilityLifetime = 1f;
    [SerializeField] protected int abilityDamage = 100;
    [SerializeField] protected float abilityRange = 5f;

    protected double abilityDespawnTime;

    protected Transform positionFollowTransform = null;
    protected Transform rotationFollowTransform = null;

    private Vector3 positionOffset = Vector3.zero;
    private Vector3 rotationOffset = Vector3.zero;


    [Rpc(SendTo.Server)]
    public virtual void InitialiseAbilityRpc(ulong clientId)
    {
        shooterClientId = clientId;
        abilityDespawnTime = NetworkManager.Singleton.ServerTime.Time + abilityLifetime;
        shooter = FindShooter();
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
                target.TakeDamage(abilityDamage, shooter);
            }
        }
    }


    protected virtual void Update()
    {
        if (!IsServer)
            return;


        if (positionFollowTransform != null)
        {
            transform.position = positionFollowTransform.position + (rotationFollowTransform.up * positionOffset.y);
        }


        if (rotationFollowTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationFollowTransform.localRotation.eulerAngles + rotationOffset);
        }


        if(NetworkManager.Singleton.ServerTime.Time >= abilityDespawnTime)
        {
            DespawnAbility();
            NetworkObject.Despawn();
        }
    }


    protected virtual void FixedUpdate()
    {

    }


    protected virtual void DespawnAbility()
    {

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
    protected virtual void DespawnAbility()
    {

    }

    public float GetAbilityLifetime()
    {
        return abilityLifetime;
    }


    public void SetFollowTransforms(Transform followPos, Transform followRot)
    {
        positionFollowTransform = followPos;
        rotationFollowTransform = followRot;
    }

    public void SetFollowOffsets(Vector3 posOffset, Vector3 rotOffset)
    {
        positionOffset = posOffset;
        rotationOffset = rotOffset;
    }

}
