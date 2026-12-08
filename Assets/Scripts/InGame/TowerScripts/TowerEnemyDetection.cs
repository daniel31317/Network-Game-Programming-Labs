using Unity.Netcode;
using UnityEngine;

public class TowerEnemyDetection : NetworkBehaviour
{
    [SerializeField] private NetworkTower towerGuardianRef;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if(target.GetPlayerTeam() != towerGuardianRef.GetTeam())
            {
                towerGuardianRef.AddEnemyToList(other.GetComponent<NetworkObject>());
            }
        }

        NetworkMinion minion = other.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != towerGuardianRef.GetTeam())
            { 
                towerGuardianRef.AddEnemyToList(other.GetComponent<NetworkObject>());
            }
        }
    }


    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (!target.GetIsAlive())
            {
                towerGuardianRef.RemoveEnemyFromList(collision.GetComponent<NetworkObject>());
            }
        }
    }



    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetPlayerTeam() != towerGuardianRef.GetTeam())
            {
                towerGuardianRef.RemoveEnemyFromList(other.GetComponent<NetworkObject>());
            }
        }



        NetworkMinion minion = other.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != towerGuardianRef.GetTeam())
            {
                towerGuardianRef.RemoveEnemyFromList(other.GetComponent<NetworkObject>());
            }
        }
    }
}
