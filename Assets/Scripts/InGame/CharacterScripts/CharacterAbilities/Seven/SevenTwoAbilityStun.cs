using System;
using UnityEngine;

public class SevenTwoAbilityStun : Debuff
{
    //aplly stun to player so they cant move
    public override void ApplyDebuff(ulong shooterClientId)
    {
        debuffAliveTime = 1.5f;

        base.ApplyDebuff(shooterClientId);

        NetworkPlayerCharacter npc = GetComponent<NetworkPlayerCharacter>();

        npc.SetPlayerState(NetworkPlayerCharacter.PlayerStateFlags.IsStunned, true);
    }

    protected override void DebuffFinished()
    {
        NetworkPlayerCharacter shooter = FindShooter();

        NetworkPlayerCharacter npc = GetComponent<NetworkPlayerCharacter>();

        npc.SetPlayerState(NetworkPlayerCharacter.PlayerStateFlags.IsStunned, false);
    }

}
