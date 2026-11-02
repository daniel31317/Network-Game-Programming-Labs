using System;
using Unity.Netcode;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsTwoAbility : Ability
{

    private NetworkPlayerCharacter target = null;

    private Rigidbody2D shooterRb;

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
 
                target.SetRigidBodyTypeClientRpc(RigidbodyType2D.Kinematic);

                SetIfCollisionDetectedBetweenObjectsClientRpc(shooter.GetComponent<NetworkObject>(), target.GetComponent<NetworkObject>(), true);

                target.UpdateIfPlayerCanMoveRpc(false);

                target.StartBeingGrabbedClientRpc(shooter.GetComponent<NetworkObject>(), new Vector2(0f, 2f));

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
            

    }


    protected override void DespawnAbility()
    {
        target.SetRigidBodyTypeClientRpc(RigidbodyType2D.Dynamic);

        SetIfCollisionDetectedBetweenObjectsClientRpc(shooter.GetComponent<NetworkObject>(), target.GetComponent<NetworkObject>(), false);

        target.UpdateIfPlayerCanMoveRpc(true);

        target.StopBeingGrabbedClientRpc();
    }


    [Rpc(SendTo.Everyone)]
    private void SetIfCollisionDetectedBetweenObjectsClientRpc(NetworkObjectReference shooterRef, NetworkObjectReference targetRef, bool ignore)
    {
        if (shooterRef.TryGet(out NetworkObject shooterObj) && targetRef.TryGet(out NetworkObject targetObj))
        {
            Collider2D sCollider = shooterObj.GetComponent<Collider2D>();
            Collider2D tCollider = targetObj.GetComponent<Collider2D>();

            if (sCollider != null && tCollider != null)
            {
                Physics2D.IgnoreCollision(tCollider, sCollider, ignore);
            }
        }
    }



}

