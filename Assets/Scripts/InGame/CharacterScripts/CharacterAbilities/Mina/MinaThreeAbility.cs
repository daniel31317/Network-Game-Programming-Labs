using UnityEngine;

public class MinaThreeAbility : Debuff
{
    public override void ApplyDebuff(ulong shooterClientId)
    {
        base.ApplyDebuff(shooterClientId);
        debuffCompletion += 20;

        if(debuffCompletion >= 100)
        {
            GetComponent<NetworkPlayerCharacter>().TakeDamage(debuffDamange, FindShooter());
            Destroy(this);
        }
    }
}
