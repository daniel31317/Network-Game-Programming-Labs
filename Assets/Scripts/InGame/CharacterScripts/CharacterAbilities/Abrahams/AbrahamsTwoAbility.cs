using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsTwoAbility : Ability
{

    private NetworkPlayerCharacter target = null;


    protected override void UseAbility()
    {

    }


    protected override void OnTriggerEnter2D(Collider2D other)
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
                target.UpdateIfPlayerCanMoveServerRpc(false);

                target.UpdateRigidbodyAndInterpolateEveryoneRpc(true);

                target.SetParentNetworkObjectServerRpc(shooter.GetComponent<NetworkObject>());

                target.TakeDamage(Mathf.CeilToInt(abilityDamage), shooter);
            }
            else
            {
                //null target again if it was user detected
                target = null;
            }
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        return;
    }
    protected override void OnTriggerExit2D(Collider2D collision)
    {
        return;
    }



    protected override bool DespawnAbility()
    {
        if(target != null)
        {
            target.UpdateIfPlayerCanMoveServerRpc(true);

            target.UpdateRigidbodyAndInterpolateEveryoneRpc(false);

            target.ClearParentNetworkObjectServerRpc();
  
        }

        return true;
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

            target.SetLocalPLayerPositionOwnerRpc(positionOffset);

        }

    }



}

