using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsFourAbility : Ability
{

    private NetworkVariable<bool> HasUsedAbility = new NetworkVariable<bool>(false);


    [Rpc(SendTo.Server)]
    public void ApplyAbilityDamageInRadiusServerRpc()
    {
        Collider2D[] foundColliders = Physics2D.OverlapCircleAll(transform.position, abilityRange / 2f);

        foreach (Collider2D coll in foundColliders)
        {
            ApplyDamageToCollider(coll);
        }
    }


    protected override bool DespawnAbility()
    {
        if (!IsServer)
            return false;

        if(!HasUsedAbility.Value)
        {
            AbrahamsCharacter character = (AbrahamsCharacter)shooter;

            if (character != null)
            {
                character.SetUsedAbilityOwnerRpc(true);

                return false;
            }
        }


        //return the follow transform to object pool here so we dont telport the abiltyi too early
        ObjectPoolingManager.ReturnObjectToPool(positionFollowTransform.gameObject, true);

        return true;
    }


    [Rpc(SendTo.Server)]
    public void SetHasUsedAbilityServerRpc(bool hasUsed)
    {
        this.HasUsedAbility.Value = hasUsed;

        abilityDespawnTime = Time.time + 0.4;
    }



}

