using System;
using UnityEngine;

public class SevenTwoAbilityStun : Debuff
{
    private int ExtraDamageOnHit = 20;

    public override void ApplyDebuff(ulong shooterClientId)
    {
        debuffAliveTime = 2.0f;

        base.ApplyDebuff(shooterClientId);

        NetworkPlayerCharacter npc = GetComponent<NetworkPlayerCharacter>();

        npc.SetPlayerState(NetworkPlayerCharacter.PlayerStateFlags.IsStunned, true);
    }

    protected override void DebuffFinished()
    {
        NetworkPlayerCharacter shooter = FindShooter();

        NetworkPlayerCharacter npc = GetComponent<NetworkPlayerCharacter>();

        npc.SetPlayerState(NetworkPlayerCharacter.PlayerStateFlags.IsStunned, false);

        if (npc != null)
        {
            if (npc.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                npc.TakeDamage(ExtraDamageOnHit, shooter);

                return;
            }
        }
    }

}
