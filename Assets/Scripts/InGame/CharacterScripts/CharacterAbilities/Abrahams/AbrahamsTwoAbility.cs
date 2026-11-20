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

        //if we do not apply damage then we hit no target
        if (!ApplyDamageToCollider(other))
            return;

        target = other.GetComponent<NetworkPlayerCharacter>();

        if(target == null)        
            return;
        

        target.SetParentNetworkObject(shooter.GetComponent<NetworkObject>());

        target.UpdateIfPlayerCanMove(false);

        target.UpdateRigidbodyAndInterpolateEveryoneRpc(true);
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
        if (!IsServer) return false;

        if (target != null)
        {
            target.UpdateIfPlayerCanMove(true);

            target.UpdateRigidbodyAndInterpolateEveryoneRpc(false);

            target.ClearParentNetworkObject();
        }

        return true;
    }

    protected override void FixedUpdate()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;

        }
        if (!IsServer)
            return;

        if (!IsSpawned)
            return;

        UpdateGrabbedTargetPosition();
    }

    private void UpdateGrabbedTargetPosition()
    {
        if (target != null)
        {
            Vector3 positionOffset = shooter.GetForwardDirection() * 1.5f;

            target.SetLocalPlayerPositionOwnerRpc(positionOffset);
        }
    }



}

