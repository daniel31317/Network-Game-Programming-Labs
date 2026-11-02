using System;
using Unity.Netcode;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsTwoAbility : Ability
{

    private NetworkPlayerCharacter target = null;
    private Rigidbody2D targetRb;
    private Rigidbody2D shooterRb;

    Collider2D targetCollider;
    Collider2D shooterCollider;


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
                targetRb = target.GetComponent<Rigidbody2D>();
                targetRb.bodyType = RigidbodyType2D.Kinematic;
                targetRb.linearVelocity = Vector2.zero;
                targetRb.angularVelocity = 0f;

                targetCollider = target.GetComponent<Collider2D>();
                shooterCollider = shooter.GetComponent<Collider2D>();

                Physics2D.IgnoreCollision(targetCollider, shooterCollider, true);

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



    protected override void Update()
    {
        base.Update();

        if (!IsServer)
            return;

        if (!IsSpawned)
        {
            if (target != null)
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
        if(target != null && targetRb != null)
        {
            //just ahving the position offset meant the enemy player was laggingbehind so add prediction
            Vector2 positionOffset = (Vector2)shooter.GetForwardDirection() * 2f;
            //Vector2 futurePosition = shooterRb.linearVelocity * Time.fixedDeltaTime;
            Vector2 desiredPosition = shooterRb.position + positionOffset; //+ futurePosition;

            target.MoveTargetRigidBodyClientRpc(desiredPosition);

        }

    }



}

