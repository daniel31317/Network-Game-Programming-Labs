using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class SevenTwoAbility : Ability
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


    protected override void AbilityDespawn()
    {
        if (!IsServer)
            return;

        float closestDistanceSqr = float.MaxValue;
        NetworkPlayerCharacter closestNPC = null;

        for(int i = 0; i < targetsForStun.Count; i++)
        {
            float distance = Vector3.SqrMagnitude(targetsForStun[i].transform.position - shooter.transform.position);
            if(distance < closestDistanceSqr)
            {
                closestDistanceSqr = distance;
                closestNPC = targetsForStun[i];
            }
        }

        if(closestNPC != null)
        {
            SevenTwoAbilityStun stas = closestNPC.gameObject.AddComponent<SevenTwoAbilityStun>();
            stas.ApplyDebuff(shooterClientId.Value);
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
}
