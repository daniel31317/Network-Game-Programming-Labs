using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsTwoAbility : Ability
{

    private NetworkPlayerCharacter target = null;
    private Rigidbody2D shooterRb;

    private Collider2D targetCollider;
    private Collider2D shooterCollider;


    protected override void UseAbility()
    {
        shooterRb = shooter.GetComponent<Rigidbody2D>();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!IsServer)
            return;

        if (target != null)
            return;

        target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                target.IgnoreCollisionBetweenNetworkObjectRpc(shooter.GetComponent<NetworkObject>(), target.GetComponent<NetworkObject>(), true);

                target.UpdateIfPlayerCanMoveRpc(false);

                target.UpdatePlayerNetworkRigidbody2DRpc(true);

                target.SetParentNetworkObjectRpc(shooter.GetComponent<NetworkObject>());

                target.TakeDamage(Mathf.CeilToInt(abilityDamage), shooter);
            }
            else
            {
                //null target again if it was user detected
                target = null;
            }
        }
    }



    protected override void DespawnAbility()
    {
        if(target != null)
        {
            target.IgnoreCollisionBetweenNetworkObjectRpc(shooter.GetComponent<NetworkObject>(), target.GetComponent<NetworkObject>(), false);

            target.UpdateIfPlayerCanMoveRpc(true);

            target.UpdatePlayerNetworkRigidbody2DRpc(false);

            target.ClearParentNetworkObjectRpc();
            
        }
    }

    protected override void FixedUpdate()
    {
        if (!IsServer)
            return;

        if (!IsSpawned)
            return;

        UpdateGrabbedTargetPosition();
    }

    private void UpdateGrabbedTargetPosition()
    {
        if(target != null)
        {
            Vector3 positionOffset = shooter.GetForwardDirection() * 1.5f;

            target.UpdateLocalPlayerPositionRpc(positionOffset);

        }

    }



}

