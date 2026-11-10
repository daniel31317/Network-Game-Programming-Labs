using Unity.Netcode;
using UnityEngine;

public class TowerEnemyDetection : NetworkBehaviour
{
    [SerializeField] private TowerGuardian towerGuardianRef;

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
    }
}
