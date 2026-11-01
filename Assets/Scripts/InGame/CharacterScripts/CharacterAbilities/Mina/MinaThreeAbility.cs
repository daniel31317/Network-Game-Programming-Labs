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
        GetComponent<NetworkPlayerCharacter>().TakeDamage(ExtraDamageOnHit, shooter);

        if (debuffCompletion >= 100)    
        {
            GetComponent<NetworkPlayerCharacter>().TakeDamage(DamageOnCompletion, shooter);
            FinalDebuffApplied = true;

            MinaCharacter mina = (MinaCharacter)shooter;
            if(mina != null)
            {
                mina.AddThreeAbilityStack();
            }

        }
    }


    //remove the debuff after a certain amount of time

    protected override void Update()
    {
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
