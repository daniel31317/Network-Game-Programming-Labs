using NUnit.Framework;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class SevenTwoSelectAbility : Ability
{
    [SerializeField] private GameObject SevenTwoActiveAbilityPrefab;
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
        base.AbilityDespawn();

        if (!IsServer)
            return;


        //on despawn all current players in the ability get compared and the closest is selcted to be given the stun part of the ability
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

        if(closestNPC == null)
            return;


        Vector3 newPos = closestNPC.transform.position;
        Vector3 newRot = closestNPC.GetPlayerVisualTransform().rotation.eulerAngles;

        GameObject abilitytwo = ObjectPoolingManager.InstantiatePooledObject(SevenTwoActiveAbilityPrefab, newPos, Quaternion.Euler(newRot), true);

        if (abilitytwo.TryGetComponent<SevenTwoActiveAbility>(out SevenTwoActiveAbility abilityScript))
        {
            abilityScript.InitialiseAbility(shooterClientId.Value);
            abilityScript.SetFollowNetworkObjectId(closestNPC.GetComponent<NetworkObject>().NetworkObjectId, true);
            abilityScript.SetFollowOffsets(Vector3.zero, Vector3.zero);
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
