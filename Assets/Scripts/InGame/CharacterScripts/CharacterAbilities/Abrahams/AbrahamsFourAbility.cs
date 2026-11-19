using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.Build;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;


public class AbrahamsFourAbility : Ability
{

    private NetworkVariable<bool> HasUsedAbility = new NetworkVariable<bool>(false);

    private bool hasAppliedDamage = false;

    public override void InitialiseAbility(ulong clientId)
    {
        if (!IsServer)
            return;

        base.InitialiseAbility(clientId);
        hasAppliedDamage = false;
    }


    [Rpc(SendTo.Server)]
    public void ApplyAbilityDamageInRadiusServerRpc()
    {
        Collider2D[] foundColliders = Physics2D.OverlapCircleAll(transform.position, abilityRange / 2f);

        foreach (Collider2D coll in foundColliders)
        {
            ApplyDamageToCollider(coll);
        }

        hasAppliedDamage = true;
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

        //dont despawn until we ahve attemted to apply damage even if nothing was hit still wait to despawn
        return hasAppliedDamage;
    }


    [Rpc(SendTo.Server)]
    public void SetHasUsedAbilityServerRpc(bool hasUsed)
    {
        HasUsedAbility.Value = hasUsed;

        abilityDespawnTime = Time.time + 0.6;

        Debug.Log($"Used Ability, New End Time {abilityDespawnTime}, Has Used Ability {HasUsedAbility.Value}, Position {transform.position}");
    }



}

