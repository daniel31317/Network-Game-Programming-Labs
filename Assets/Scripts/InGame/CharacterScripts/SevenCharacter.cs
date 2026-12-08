using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class SevenCharacter : NetworkPlayerCharacter
{
    private bool isCurrentlyBurstFiring = false;

    private NetworkVariable<bool> ThreeAbiltiyActive = new NetworkVariable<bool>(false);

    [SerializeField] private float threeAbiltiyDuration; 
    private float threeAbilityEndTime;
    [SerializeField] private float threeAbilityRicochets = 2;
    [SerializeField] private float ricochetDistance = 5;
    [SerializeField] private float burstFireRateServer = 0.1f;
    [SerializeField] private int serverCurrentBulletsInBurst = 3;
    [SerializeField] private float serverThreeAbilityShockDamage = 10;



    protected override void ShootInputPressed()
    {
        if (isCurrentlyBurstFiring)
            return;

        StartCoroutine(StartBurstFireCoroutine());
    }


    private IEnumerator StartBurstFireCoroutine()
    {
        int bulletsToFire = Mathf.Min(CurrentAmmo.Value, 3);
        isCurrentlyBurstFiring = true;

        while(bulletsToFire > 0)
        {
            if (PauseManager.instance.GetPausedStatus())
            {
                yield return null;
                continue;
            }

            if (_currentAmmo <= 0)
            {
                _nextFireTime = Time.time + serverFireInterval;
                break;
            }


            if(Time.time < _nextFireTime)
            {
                yield return null;
                continue;
            }


            _unconfirmedClientShots++;
            _currentAmmo--;
            UpdateAmmoUI();

            if (_currentAmmo <= 0)
            {
                _reloadEndTime = Time.time + serverReloadDuration;

                RequestStartReloadServerRpc();
            }

            GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, __firePoint.position, __firePoint.rotation);
            if (temp == null)
                yield break;
            TrailRenderer trail = temp.GetComponent<TrailRenderer>();
            RaycastHit2D hit = Physics2D.Raycast(__firePoint.position, __firePoint.rotation * Vector2.up, float.MaxValue, BulletLayerMask);

            NetworkObject hitPointObj = hit.transform.gameObject.GetComponent<NetworkObject>();
            if (!ThreeAbiltiyActive.Value || hitPointObj == null)
            {
                //local (no delay)
                StartCoroutine(SpawnTrail(trail, hit.point));
                AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);
                //everyone else
                RequestBurstFireServerRpc(__firePoint.position, __firePoint.rotation, BulletLayerMask);
            }
            else
            {
                List<NetworkObject> hitObjects = new List<NetworkObject>();        
                hitObjects.Add(hitPointObj);

                for(int i = 1; i < threeAbilityRicochets + 1; i++)
                {
                    NetworkObject nextObject = GetClosestRicochetPoint(hitObjects[i - 1], hitObjects);

                    if(nextObject != null)
                    {
                        hitObjects.Add(nextObject);
                    }
                    else
                    {
                        break;
                    }
                }

                
                //local (no delay)
                StartCoroutine(SpawnRicochetTrail(trail, hitObjects));
                AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);

                //everyone else
                RequestRicochetBurstFireServerRpc(__firePoint.position, __firePoint.rotation, BulletLayerMask);
            }
            
  


            bulletsToFire--;

            //if we are either on the last bullet of the burst or have run out of bullets then we set interval to the normal fire interval
            float burstInterval = (bulletsToFire > 0 && _currentAmmo > 0) ? burstFireRateServer : serverFireInterval;
            _nextFireTime = Time.time + burstInterval;

            yield return null;
        }

        isCurrentlyBurstFiring = false;
    }


    protected override void UseAbilityOne()
    {
        base.UseAbilityOne();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityone = ObjectPoolingManager.InstantiatePooledObject(AbilityOnePrefab, newPos, Quaternion.Euler(newRot), true);
        if (abilityone == null)
            return;

        if (abilityone.TryGetComponent<SevenOneAbility>(out SevenOneAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetStartPositionAndRotation(newPos, newRot);
            abilityScript.DontFollowAnything();
        }
    }


    protected override void UseAbilityTwo()
    {
        base.UseAbilityTwo();

        Vector3 positionOffset = new Vector3(0, 3.4f, 0.0f);

        Vector3 abilityRotOffset = new Vector3(0, 0, 180);
        Vector3 abilityPositionOffset = playerVisual.transform.up * 3.4f;

        Vector3 newPos = transform.position + abilityPositionOffset;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles + abilityRotOffset;

        GameObject abilitytwo = ObjectPoolingManager.InstantiatePooledObject(AbilityTwoPrefab, newPos, Quaternion.Euler(newRot), true);
        if (abilitytwo == null)
            return;

        if (abilitytwo.TryGetComponent<SevenTwoSelectAbility>(out SevenTwoSelectAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId, true);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

    }

    protected override void UseAbilityThree()
    {
        base.UseAbilityThree();

        RequestChangeInUsingThreeAbilityRpc(true);
    }

    [Rpc(SendTo.Server)]
    //fires a ricochet bulelt on the server (client visuals may be different to server visuals due to them both checking netowrk objects position)
    //but should for the most part be accurate enough
    private void RequestRicochetBurstFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, int mask)
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < serverNextFireTime || CurrentAmmo.Value <= 0)
            return;

        if (serverIsGunHitscan)
        {
            Transform targetHit = FireHitscanWeaponBurst(spawnPosition, spawnRotation);

            if (targetHit == null)
                return;

            GameObject hitPointObj = targetHit.gameObject;

            if (hitPointObj == null)
                return;

            NetworkObject hitPointNetObj = hitPointObj.GetComponent<NetworkObject>();

            if (hitPointNetObj == null)
                return;

            List<NetworkObject> hitObjects = new List<NetworkObject>();
            hitObjects.Add(hitPointNetObj);

            //find nearest ricochet object on server and damage
            for (int i = 1; i < threeAbilityRicochets + 1; i++)
            {
                NetworkObject nextObject = GetClosestRicochetPoint(hitObjects[i - 1], hitObjects);

                if (nextObject == null)
                    break;

                if(nextObject.TryGetComponent(out NetworkPlayerCharacter npc))
                {
                    npc.TakeDamage(serverThreeAbilityShockDamage, this);
                }

                if (nextObject.TryGetComponent(out NetworkTower nt))
                {
                    nt.TakeDamage(serverThreeAbilityShockDamage, this);
                }

                if (nextObject.TryGetComponent(out NetworkMinion nm))
                {
                    nm.TakeDamage(serverThreeAbilityShockDamage, this);
                }


                hitObjects.Add(nextObject);
            }

            NetworkObjectReference[] hitObjectRefs = hitObjects.Where(ho => ho != null).Select(ho => (NetworkObjectReference)ho).ToArray();
            SpawnRicochetBulletTrailNotOwnerRpc(hitObjectRefs, RpcTarget.Not(OwnerClientId, RpcTargetUse.Temp));


            return;
        }


        FireProjectileWeaponBurst(spawnPosition, spawnRotation);

    }

    protected override void ReloadAmmo()
    {
        base.ReloadAmmo();
        serverCurrentBulletsInBurst = 3;
    }

    protected override Transform FireHitscanWeaponBurst(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        ShootBullet();

        serverCurrentBulletsInBurst--;

        bool canBurstMore = serverCurrentBulletsInBurst > 0 && CurrentAmmo.Value > 0;
        float burstInterval = canBurstMore ? burstFireRateServer : serverFireInterval;

        if (!canBurstMore)
        {
            serverCurrentBulletsInBurst = Mathf.Min(CurrentAmmo.Value, 3);
        }

        serverNextFireTime = Time.time + (burstInterval * 0.95f);

        Vector2 direction = spawnRotation * Vector2.up;

        return playerHitscanGun.Shoot(spawnPosition, direction, serverBulletDamage, this, OwnerClientId, BulletLayerMask, debuffType);
    }


    //gets closest network objects a bullet can ricochet to
    private NetworkObject GetClosestRicochetPoint(NetworkObject networkObject, List<NetworkObject> currentHitNetworkObjects)
    {
        List<NetworkObject> orderedPoints = new List<NetworkObject>();

        NetworkPlayerCharacter[] npc = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);
        NetworkMinion[] minions = FindObjectsByType<NetworkMinion>(FindObjectsSortMode.None);
        NetworkTower[] towers = FindObjectsByType<NetworkTower>(FindObjectsSortMode.None);

        for(int i = 0; i < npc.Length; i++)
        {
            if (npc[i].GetPlayerTeam() != PlayerTeam.Value && !IsAlreadyHitPoint(npc[i].NetworkObject, currentHitNetworkObjects))
            {
                orderedPoints.Add(npc[i].NetworkObject);
            }
        }

        for (int i = 0; i < towers.Length; i++)
        {
            if (towers[i].GetTeam() != PlayerTeam.Value && !IsAlreadyHitPoint(towers[i].NetworkObject, currentHitNetworkObjects))
            {
                orderedPoints.Add(towers[i].NetworkObject);
            }
        }

        for (int i = 0; i < minions.Length; i++)
        {
            if (minions[i].GetTeam() != PlayerTeam.Value && !IsAlreadyHitPoint(minions[i].NetworkObject, currentHitNetworkObjects))
            {
                orderedPoints.Add(minions[i].NetworkObject);
            }
        }

        if (networkObject == null)
            return null;

        Vector2 pos = networkObject.transform.position;

        //https://compilebytes.com/examples/csharp/sort-a-list-of-objects-by-property
        orderedPoints = orderedPoints.Where(p => p != null).OrderBy(p => ((Vector2)p.transform.position - pos).sqrMagnitude).ToList();

        if (orderedPoints.Count > 0)
        {
            if (((Vector2)orderedPoints[0].transform.position - pos).sqrMagnitude > ricochetDistance * ricochetDistance)
                return null;

            return orderedPoints[0];
        }

        return null;
    }

    private bool IsAlreadyHitPoint(NetworkObject point, List<NetworkObject> pointsToCheck)
    {
        return pointsToCheck.Contains(point);
    }



    protected override void ServerUpdate()
    {
        base.ServerUpdate();

        if (!IsServer)
            return;

        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (Time.time >= threeAbilityEndTime)
        {
            ThreeAbiltiyActive.Value = false;
        }
    }



    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingThreeAbilityRpc(bool newVal)
    {
        ThreeAbiltiyActive.Value = newVal;

        threeAbilityEndTime = Time.time + threeAbiltiyDuration;
    }



    protected override void UseAbilityFour()
    {
        base.UseAbilityFour();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityfour = ObjectPoolingManager.InstantiatePooledObject(AbilityFourPrefab, newPos, Quaternion.Euler(newRot), true);
        if (abilityfour == null)
            return;

        if (abilityfour.TryGetComponent<SevenFourAbility>(out SevenFourAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }
    }
}
