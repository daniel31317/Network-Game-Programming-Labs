using System;
using Unity.Netcode;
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
            Vector2 positionOffset = (Vector2)shooter.GetForwardDirection() * 1.5f;
            Vector2 desiredPosition = shooterRb.position + positionOffset;

            target.MoveTargetRigidBodyClientRpc(desiredPosition);

        }

    }



}

