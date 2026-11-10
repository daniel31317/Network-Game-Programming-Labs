using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class SevenFourAbility : Ability
{

    protected override void OnTriggerEnter2D(Collider2D other)
    {
        return;
    }

    protected override void OnTriggerExit2D(Collider2D other)
    {
        return;
    }

    protected override void OnTriggerStay2D(Collider2D other)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId.Value)
            {
                target.TakeDamage(Mathf.CeilToInt(abilityDamage * Time.deltaTime), shooter);
            }
        }
    }
}
