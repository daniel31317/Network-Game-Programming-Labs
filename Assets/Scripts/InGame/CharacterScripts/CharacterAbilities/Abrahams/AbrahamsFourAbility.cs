using System;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor.Build;
using UnityEngine;


public class AbrahamsFourAbility : Ability
{

    private NetworkVariable<bool> IsDetecting = new NetworkVariable<bool>(true);
    private bool serverHasTriggeredThisFrame = false;

    private NetworkVariable<bool> HasUsedAbility = new NetworkVariable<bool>(false);

    protected override void OnTriggerStay2D(Collider2D other)
    {
        if (!IsServer)
            return;

        if (!IsDetecting.Value || serverHasTriggeredThisFrame)
            return;

        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                serverHasTriggeredThisFrame = true;
                IsDetecting.Value = false;

                target.TakeDamage(abilityDamage, shooter);
            }
        }
    }

    //we dont want this detection so dont count it
    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        return;
    }

    protected override bool DespawnAbility()
    {
        if(!HasUsedAbility.Value)
        {
            AbrahamsCharacter character = (AbrahamsCharacter)shooter;

            if (character != null)
            {
                character.SetUsedAbilityClientRpc(true);
                UpdateAbilityLifetime(0.5f);

                return false;
            }
        }

        return true;
    }


    [Rpc(SendTo.Server)]
    public void SetIsDetectingRpc(bool isDetecting)
    {
        this.IsDetecting.Value = isDetecting;
    }


    [Rpc(SendTo.Server)]
    public void SetHasUsedAbilityRpc(bool hasUsed)
    {
        this.HasUsedAbility.Value = hasUsed;
    }



}

