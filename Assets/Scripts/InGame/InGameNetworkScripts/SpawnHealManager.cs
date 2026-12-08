using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class SpawnHealManager : NetworkBehaviour
{
    [SerializeField] private Team SpawnTeam;
    [SerializeField] private float SpawnHealthRegen = 60.0f;
    [SerializeField] private float SpawnDamageToEnemy = 144.0f;
    [SerializeField] private float ExtraPercentageOfHealthRegen = 6.0f;
    private float extraHealthRegen;

    private void Start()
    {
        extraHealthRegen = ExtraPercentageOfHealthRegen / 100.0f;
    }


    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsServer) 
            return;

        if (collision.gameObject == null)
            return;

        if (!collision.gameObject.TryGetComponent(out NetworkPlayerCharacter npc))
            return;

        //heal friednly
        if(npc.GetPlayerTeam() == SpawnTeam)
        {
            npc.AddHealth((SpawnHealthRegen + (npc.GetCurrentHealth() * extraHealthRegen)) * Time.fixedDeltaTime);
        }
        //kill enemy
        else
        {
            npc.TakeDamage(SpawnDamageToEnemy * Time.fixedDeltaTime, NetworkObject);
        }



    }
}
