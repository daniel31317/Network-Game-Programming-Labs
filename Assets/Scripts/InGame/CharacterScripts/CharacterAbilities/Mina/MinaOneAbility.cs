using System;
using UnityEngine;

public class MinaOneAbility : Ability
{
    [SerializeField] [Range(0, 100)] private int MissingHealthPrecentageExtraDamage = 6;

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;


        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId.Value && target.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                //always round up
                int missingHealthDamage = Mathf.CeilToInt(MissingHealthPrecentageExtraDamage / 100f * target.GetMissinghealth());

                target.TakeDamage(abilityDamage + missingHealthDamage, shooter);
            }
        }



        TowerGuardian tower = collision.GetComponent<TowerGuardian>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                //always round up
                int missingHealthDamage = Mathf.CeilToInt(MissingHealthPrecentageExtraDamage / 100f * tower.GetMissinghealth());

                tower.TakeDamage(abilityDamage + missingHealthDamage, shooter);
            }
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
