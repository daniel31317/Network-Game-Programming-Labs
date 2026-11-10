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
            if(coll.TryGetComponent<NetworkPlayerCharacter>(out NetworkPlayerCharacter npc))
            {
                if (npc.OwnerClientId != shooterClientId.Value)
                {
                    npc.TakeDamage(abilityDamage, shooter);
                }
            }
        }
    }


    protected override bool DespawnAbility()
    {
        if(!HasUsedAbility.Value)
        {
            AbrahamsCharacter character = (AbrahamsCharacter)shooter;

            if (character != null)
            {
                character.SetUsedAbilityOwnerRpc(true);
                UpdateAbilityLifetimeServerRpc(0.5f);

                return false;
            }
        }

        return true;
    }


    [Rpc(SendTo.Server)]
    public void SetHasUsedAbilityServerRpc(bool hasUsed)
    {
        this.HasUsedAbility.Value = hasUsed;
    }



}

