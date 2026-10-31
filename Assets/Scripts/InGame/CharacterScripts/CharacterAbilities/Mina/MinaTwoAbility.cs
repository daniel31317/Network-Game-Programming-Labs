using UnityEngine;

public class MinaTwoAbility : Ability
{
    protected override void UseAbility()
    {
        NetworkPlayerCharacter shooter = FindShooter();

        shooter.RequestTeleportPlayerRpc(transform.position + (transform.up * abilityRange));
    }
}
