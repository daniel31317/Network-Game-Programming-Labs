using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class SevenTwoActiveAbility : Ability
{

    private List<NetworkPlayerCharacter> targetsForStun = new List<NetworkPlayerCharacter>();

    public override void InitialiseAbility(ulong clientId)
    {
        base.InitialiseAbility(clientId);

        if (!IsServer)
            return;

        targetsForStun.Clear();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;


        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId.Value && target.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                targetsForStun.Add(target);
            }
        }
    }


    protected override void OnTriggerStay2D(Collider2D collision)
    {
        return;
    }
    protected override void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId.Value && target.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                targetsForStun.Remove(target);
            }
        }
    }


    protected override void AbilityDespawn()
    {
        base.AbilityDespawn();

        if (!IsServer)
            return;

        //stuns all players in radius
        for (int i = 0; i < targetsForStun.Count; i++)
        {
            SevenTwoAbilityStun stas = targetsForStun[i].gameObject.AddComponent<SevenTwoAbilityStun>();
            stas.ApplyDebuff(shooterClientId.Value);
            targetsForStun[i].TakeDamage(abilityDamage, shooter);
        }
    }
}
