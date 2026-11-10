using NUnit.Framework;
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class TowerGuardian : NetworkBehaviour
{
    [SerializeField] private Transform towerVisual;
    [SerializeField] private Transform leftEye;
    [SerializeField] private Transform rightEye;
    [SerializeField] private GameObject towerProjectilePrefab;

    private TowerProjectile leftEyeTowerProjectile;
    private TowerProjectile rightEyeTowerProjectile;


    [SerializeField] private NetworkVariable<Team> team = new NetworkVariable<Team>();
    [SerializeField] private NetworkVariable<ulong> currentTargetEnemyId = new NetworkVariable<ulong>();
    [SerializeField] private NetworkVariable<ulong> leftProjectileNetworkObjectId = new NetworkVariable<ulong>();
    [SerializeField] private NetworkVariable<ulong> rightProjectileNetworkObjectId = new NetworkVariable<ulong>();
    [SerializeField] private List<NetworkObject> enemiesInRange = new List<NetworkObject>();

    private bool infoBound = false;


    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {

            //left eye
            GameObject temp = Instantiate(towerProjectilePrefab, transform.position, transform.rotation);

            if (temp.TryGetComponent<NetworkObject>(out NetworkObject leftNetObj))
            {
                leftNetObj.Spawn(destroyWithScene: true);
                leftProjectileNetworkObjectId.Value = leftNetObj.NetworkObjectId;
            }

            if (temp.TryGetComponent<TowerProjectile>(out TowerProjectile ltp))
            {
                leftEyeTowerProjectile = ltp;
                leftEyeTowerProjectile.SetPointA(leftEye);
            }



            //right eye

            temp = Instantiate(towerProjectilePrefab, transform.position, transform.rotation);

            if (temp.TryGetComponent<NetworkObject>(out NetworkObject rightNetObj))
            {
                rightNetObj.Spawn(destroyWithScene: true);
                rightProjectileNetworkObjectId.Value = rightNetObj.NetworkObjectId;
            }

            if (temp.TryGetComponent<TowerProjectile>(out TowerProjectile rtp))
            {
                rightEyeTowerProjectile = rtp;
                rightEyeTowerProjectile.SetPointA(rightEye);
            }
        }

    }




    private void Update()
    {
        if(!infoBound)
        {
            BindInfoForOwner();
        }


        //get closest enemy on server
        if (IsServer)
        {
            if (enemiesInRange.Count > 0)
            {
                currentTargetEnemyId.Value = GetClosestEnemy();
                leftEyeTowerProjectile.ShouldFire(true);
                rightEyeTowerProjectile.ShouldFire(true);
            }
            else
            {
                leftEyeTowerProjectile.ShouldFire(false);
                rightEyeTowerProjectile.ShouldFire(false);
                return;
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



            if (leftEyeTowerProjectile != null || rightEyeTowerProjectile != null)
            {
                leftEyeTowerProjectile.SetPointB(targetObject.transform);
                rightEyeTowerProjectile.SetPointB(targetObject.transform);
            }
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



    private void BindInfoForOwner()
    {
        int countBound = 0;

        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(leftProjectileNetworkObjectId.Value, out NetworkObject leftProj))
        {
            if (leftProj.TryGetComponent<TowerProjectile>(out TowerProjectile ltp))
            {
                leftEyeTowerProjectile = ltp;
                leftEyeTowerProjectile.SetPointA(leftEye);
                countBound++;
            }
        }


        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(rightProjectileNetworkObjectId.Value, out NetworkObject rightProj))
        {
            if (rightProj.TryGetComponent<TowerProjectile>(out TowerProjectile rtp))
            {
                rightEyeTowerProjectile = rtp;
                rightEyeTowerProjectile.SetPointA(rightEye);
                countBound++;
            }
        }


        if(countBound == 2)
        {
            infoBound = true;
        }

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
