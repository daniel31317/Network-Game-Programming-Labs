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

        NetworkPlayerCharacter hitCharacter = other.GetComponent<NetworkPlayerCharacter>();

        if (hitCharacter != null)
        {
            if (hitCharacter.OwnerClientId != shooterClientId.Value)
            {
                target = hitCharacter;

                target.UpdateIfPlayerCanMove(false);

                target.UpdateRigidbodyAndInterpolateEveryoneRpc(true);

                target.TakeDamage(Mathf.CeilToInt(abilityDamage), shooter);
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
        if (!IsServer) return false;

        if (target != null)
        {
            target.UpdateIfPlayerCanMove(true);

            target.UpdateRigidbodyAndInterpolateEveryoneRpc(false);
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
        if (target != null)
        {
            Vector3 positionOffset = shooter.GetForwardDirection() * 1.5f;

            target.SetLocalPLayerPositionOwnerRpc(positionOffset);

        }

    }



}

