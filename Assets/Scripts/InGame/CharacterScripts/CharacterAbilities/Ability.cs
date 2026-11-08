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
    public virtual void InitialiseAbilityServerRpc(ulong clientId)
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
    protected virtual void OnTriggerStay2D(Collider2D collision)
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
    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsServer)
            return;
    }


    protected virtual void Update()
    {
        if (!IsServer)
            return;


        if (positionFollowTransform != null)
        {
            Vector3 offset = Vector3.zero;

            if(rotationFollowTransform != null)
            {
                offset = rotationFollowTransform.up * positionOffset.y;
            }

            transform.position = positionFollowTransform.position + offset;
        }


        if (rotationFollowTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationFollowTransform.localRotation.eulerAngles + rotationOffset);
        }


        if(NetworkManager.Singleton.ServerTime.Time >= abilityDespawnTime)
        {
            if(DespawnAbility())
            {
                NetworkObject.Despawn();
            }
        }
    }


    protected virtual void FixedUpdate()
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

    protected virtual bool DespawnAbility()
    {
        return true;
    }

    public float GetAbilityLifetime()
    {
        return abilityLifetime;
    }

    public void StopFollowingTransforms()
    {
        positionFollowTransform = null;
        rotationFollowTransform = null;
    }


    public void SetStartPositionAndRotation(Vector3 pos, Vector3 rot)
    {
        transform.position = pos;
        transform.rotation = Quaternion.Euler(rot);
    }

    [Rpc(SendTo.Server)]
    public void UpdateAbilityLifetimeServerRpc(float newLifetime)
    {
        abilityDespawnTime = NetworkManager.Singleton.ServerTime.Time + newLifetime;
    }

    public virtual void SetFollowTransforms(Transform followPos, Transform followRot)
    {
        positionFollowTransform = followPos;
        rotationFollowTransform = followRot;
    }

    public virtual void SetFollowOffsets(Vector3 posOffset, Vector3 rotOffset)
    {
        positionOffset = posOffset;
        rotationOffset = rotOffset;
    }

}
