using System;
using UnityEngine;

public class MinaThreeAbility : Debuff
{
    private int ExtraDamageOnHit = 5;
    private int DamageOnCompletion = 67;

    private bool FinalDebuffApplied = false;
    private float DebuffCompletedTimeout = 10;


    public override void ApplyDebuff(ulong shooterClientId)
    {
        base.ApplyDebuff(shooterClientId);
        //so it has to be applied 6 times to activate


        //check for if the debuff is applied since this debuff has timeout on completion
        if(FinalDebuffApplied)
        {
            return;
        }

        NetworkPlayerCharacter shooter = FindShooter();

        debuffCompletion += 17;

        NetworkPlayerCharacter npc = GetComponent<NetworkPlayerCharacter>();

        if(npc != null)
        {
            if (npc.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                npc.TakeDamage(ExtraDamageOnHit, shooter);

                if (debuffCompletion >= 100)
                {
                    npc.TakeDamage(DamageOnCompletion, shooter);
                    FinalDebuffApplied = true;

                    MinaCharacter mina = (MinaCharacter)shooter;
                    if (mina != null)
                    {
                        mina.AddThreeAbilityStack();
                    }

                }

                return;
            }


        }

        //tower
        NetworkMinion minion = GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                minion.TakeDamage(ExtraDamageOnHit, shooter);

                //tower dont give stack
                if (debuffCompletion >= 100)
                {
                    minion.TakeDamage(DamageOnCompletion, shooter);
                    FinalDebuffApplied = true;
                }

                return;
            }
        }


        //tower
        NetworkTower tower = GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                tower.TakeDamage(ExtraDamageOnHit, shooter);

                //tower dont give stack
                if (debuffCompletion >= 100)
                {
                    tower.TakeDamage(DamageOnCompletion, shooter);
                    FinalDebuffApplied = true;
                }

                return;
            }
        }

    }


    //remove the debuff after a certain amount of time

    protected override void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        base.Update();
        if(FinalDebuffApplied)
        {
            DebuffCompletedTimeout -= Time.deltaTime;

            if(DebuffCompletedTimeout <= 0)
            {
                Destroy(this);
            }
        }

    }


}
