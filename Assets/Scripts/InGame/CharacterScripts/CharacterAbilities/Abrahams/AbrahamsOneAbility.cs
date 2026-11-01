using System;
using UnityEditor.Build;
using UnityEngine;


public class AbrahamsOneAbility : Ability
{

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!IsServer)
            return;
        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                NetworkPlayerCharacter shooter = FindShooter();

                target.TakeDamage(Mathf.CeilToInt(abilityDamage * Time.deltaTime), shooter);
            }
        }
    }


}

