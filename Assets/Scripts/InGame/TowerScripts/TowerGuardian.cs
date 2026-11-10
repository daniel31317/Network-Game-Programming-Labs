using NUnit.Framework;
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class TowerGuardian : NetworkBehaviour
{
    [SerializeField] private Transform towerVisual;


    [SerializeField] private NetworkVariable<Team> team = new NetworkVariable<Team>();
    [SerializeField] private NetworkVariable<ulong> currentTargetEnemyId = new NetworkVariable<ulong>();
    [SerializeField] private List<NetworkObject> enemiesInRange = new List<NetworkObject>();

    private void Update()
    {
        //get closest enemy on server
        if (IsServer)
        {
            if (enemiesInRange.Count > 0)
            {
                currentTargetEnemyId.Value = GetClosestEnemy();
            }
        }
        
        //only rotate viusal on client
        if(!IsServer && !IsClient)
        {
            return;
        }


        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(currentTargetEnemyId.Value, out NetworkObject targetObject))
        {
            Vector2 direction = (Vector2)targetObject.transform.position - (Vector2)towerVisual.position;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

            towerVisual.rotation = Quaternion.Euler(0, 0, angle);
        }    
    }

    private ulong GetClosestEnemy()
    {
        float closestDistance = float.MaxValue;
        NetworkObject closestEnemy = null;


        for(int i = 0; i < enemiesInRange.Count; i++)
        {
            float dist = Vector3.SqrMagnitude(transform.position - enemiesInRange[i].transform.position);
            if(dist < closestDistance)
            {
                closestDistance = dist;
                closestEnemy = enemiesInRange[i];
            }
        }

        return closestEnemy.NetworkObjectId;

    }

    public void SetTeam(Team newTeam)
    {
        if (!IsServer)
            return;

        team.Value = newTeam;
    }

    public Team GetTeam()
    {
        return team.Value;
    }

    public void AddEnemyToList(NetworkObject enemy)
    {
        if (!IsServer)
            return;

        enemiesInRange.Add(enemy);
    }


    public void RemoveEnemyFromList(NetworkObject enemy)
    {
        if (!IsServer)
            return;

        enemiesInRange.Remove(enemy);
    }

}
