using System;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class AbrahamsCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    private NetworkVariable<bool> usingTwoAbility = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> usingFourAbility = new NetworkVariable<bool>(false);
    private float chargeEndTimeServer = 0.0f;
    private float chargeDuration = 0.0f;

    [SerializeField] private GameObject TransformFollowMouseWorldPosPrefab;

    [SerializeField] private float chargeSpeed = 10f;
    [SerializeField] private int bulletsFiredPerShot = 9;
    [SerializeField] private int bulletSpreadDegrees = 30;
    private NetworkObject followTransformObject;
    private NetworkObject abilityFourObject;

    private bool usedAbilityFour = false;

    private bool followObjectDespawned = false;


    protected override void ShootInputPressed()
    {
        _nextFireTime = Time.time + serverFireInterval;


        _unconfirmedClientShots++;
        _currentAmmo--;
        UpdateAmmoUI();

        if (_currentAmmo <= 0)
        {
            _reloadEndTime = Time.time + serverReloadDuration;

            RequestStartReloadServerRpc();
        }


        float startingAngle = (float)bulletSpreadDegrees / 2.0f;
        float angle = (float)bulletSpreadDegrees / ((float)bulletsFiredPerShot - 1.0f);

        startingAngle *= -1;

        AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);

        //fan the bullets out from -starting angle to starting angle every angle increment
        for (int i = 0; i < bulletsFiredPerShot; i++)
        {
            Quaternion rot = Quaternion.Euler(
                __firePoint.rotation.eulerAngles.x,
                __firePoint.rotation.eulerAngles.y,
                __firePoint.rotation.eulerAngles.z + startingAngle);


            GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, __firePoint.position, rot);

            if (temp == null)
                return;

            TrailRenderer trail = temp.GetComponent<TrailRenderer>();
            RaycastHit2D hit = Physics2D.Raycast(__firePoint.position, rot * Vector2.up, float.MaxValue, BulletLayerMask);

            //local (no delay)
            StartCoroutine(SpawnTrail(trail, hit.point));

            //everyone else
            startingAngle += angle;
        }

        RequestFireServerRpc(__firePoint.position, __firePoint.rotation, BulletLayerMask);
    }



    [Rpc(SendTo.Server)]
    //fires a fan of bullets on the server
    protected override void RequestFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, int mask)
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < serverNextFireTime || CurrentAmmo.Value <= 0)
            return;

        if (serverIsGunHitscan)
        {
            //fan the bullets out from -starting angle to starting angle every angle increment
            float startingAngle = (float)bulletSpreadDegrees / 2.0f;
            float angle = (float)bulletSpreadDegrees / ((float)bulletsFiredPerShot - 1.0f);

            startingAngle *= -1;

            for (int i = 0; i < bulletsFiredPerShot; i++)
            {
                Quaternion rot = Quaternion.Euler(
                spawnRotation.eulerAngles.x,
                spawnRotation.eulerAngles.y,
                spawnRotation.eulerAngles.z + startingAngle);

                FireHitscanWeapon(spawnPosition, rot);

                RaycastHit2D hit = Physics2D.Raycast(spawnPosition, rot * Vector2.up, float.MaxValue, mask);
                SpawnBulletTrailNotOwnerRpc(hit.point, RpcTarget.Not(OwnerClientId, RpcTargetUse.Temp));

                startingAngle += angle;
            }


            ShootBullet();

            return;
        }
        FireProjectileWeapon(spawnPosition, spawnRotation);
    }

    //override so we dont shoot 9 bullets at once
    protected override Transform FireHitscanWeapon(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        Vector2 direction = spawnRotation * Vector2.up;

        return playerHitscanGun.Shoot(spawnPosition, direction, serverBulletDamage, this, OwnerClientId, BulletLayerMask, debuffType);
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

        if (abilityone.TryGetComponent<AbrahamsOneAbility>(out AbrahamsOneAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

    }


    protected override void UseAbilityTwo()
    {
        base.UseAbilityTwo();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityone = ObjectPoolingManager.InstantiatePooledObject(AbilityTwoPrefab, newPos, Quaternion.Euler(newRot), true);

        if (abilityone == null)
            return;

        if (abilityone.TryGetComponent<AbrahamsTwoAbility>(out AbrahamsTwoAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            chargeDuration = abilityScript.GetAbilityLifetime();
        }


        usingTwoAbility.Value = true;
        chargeEndTimeServer = Time.time + (chargeDuration * 0.95f);
    }


    //override some things if using ability 2 to charge
    protected override void HandlePlayerMovement()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive))
            return;


        if(!usingTwoAbility.Value)
        {
            base.HandlePlayerMovement();
        }
        else
        {
            float speed = chargeSpeed;

            rb.linearVelocity = playerVisual.transform.up * speed;
        }


    }






    protected override void UseAbilityFour()
    {
        if(usingFourAbility.Value)
            return;

        base.UseAbilityFour();

        SetUsedAbilityOwnerRpc(false);
        ResetFollowObjectDespawnedOwnerRpc();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityfour = ObjectPoolingManager.InstantiatePooledObject(AbilityFourPrefab, newPos, Quaternion.Euler(newRot), true);

        if (abilityfour == null)
            return;

        GameObject followTransform = ObjectPoolingManager.InstantiatePooledObject(TransformFollowMouseWorldPosPrefab, newPos, Quaternion.Euler(newRot), true, true, OwnerClientId);

        if (followTransform == null)
            return;

        SetNetworkObjectsOwnerRpc(followTransform.GetComponent<NetworkObject>(), abilityfour.GetComponent<NetworkObject>());

        if (abilityfour.TryGetComponent<AbrahamsFourAbility>(out AbrahamsFourAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(followTransform.GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

        usingFourAbility.Value = true;
        canRequestLerp = true;
        requestedLerpDuration = 0.3f;
    }


    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingFourAbilityServerRpc(bool val)
    {
        usingFourAbility.Value = val;
    }



    [Rpc(SendTo.Owner)]
    private void SetNetworkObjectsOwnerRpc(NetworkObjectReference followTransformNetworkObjectRef, NetworkObjectReference abilityFourNetworkObjectRef)
    {
        StartCoroutine(SetNetworkFollowObjectsOnceVisible(followTransformNetworkObjectRef, abilityFourNetworkObjectRef));
    }



    private IEnumerator SetNetworkFollowObjectsOnceVisible(NetworkObjectReference followTransformNetworkObjectRef, NetworkObjectReference abilityFourNetworkObjectRef)
    {
        NetworkObject follow;
        NetworkObject ability;

        while (!followTransformNetworkObjectRef.TryGet(out follow))
        {
            yield return null;
        }

        while (!abilityFourNetworkObjectRef.TryGet(out ability))
        {
            yield return null;
        }

        followTransformObject = follow;
        abilityFourObject = ability;
    }



    protected override void Update()
    {
        base.Update();

        if (!IsOwner)
            return;

        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if(!IsPlayerStateActive(PlayerStateFlags.IsAlive))
        {
            followTransformObject = null;
            followObjectDespawned = true;
            abilityFourObject = null;
            RequestChangeInUsingFourAbilityServerRpc(false);
            return;
        }

        if (followTransformObject == null)
            return;

        if (!followTransformObject.IsSpawned)
            return;

        if (followObjectDespawned)
            return;

        if (abilityFourObject == null)
            return;

        if (!usingFourAbility.Value)
            return;

        Vector3 mousePosition = Input.mousePosition;

        if (Camera.main != null)
        {
            mousePosition.z = Mathf.Abs(Camera.main.transform.position.z);
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePosition);
            mouseWorldPos.z = 0f;
            followTransformObject.transform.position = mouseWorldPos;
            UpdateFollowObjectPositionServerRpc(mouseWorldPos);
        }



        if ((_controls.Player.AbilityConfirm.WasPressedThisFrame() || usedAbilityFour))
        {
            RequestChangeInUsingFourAbilityServerRpc(false);

            AbrahamsFourAbility afour = abilityFourObject.GetComponent<AbrahamsFourAbility>();

            afour.SetHasUsedAbilityServerRpc(true);
            afour.StopFollowingTransforms();

            StartCoroutine(StartAbilityLerpPosition(followTransformObject.transform.position, 0.3f));
            UpdateIfPlayerCanMoveServerRpc(false);

            followObjectDespawned = true;

        }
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

        if ((Time.time >= chargeEndTimeServer && usingTwoAbility.Value) || IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            usingTwoAbility.Value = false;
        }

        if (usingFourAbility.Value && IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            usingFourAbility.Value = false;
        }
    }




    [Rpc(SendTo.Server)]
    private void UpdateFollowObjectPositionServerRpc(Vector3 newWorldPosition)
    {
        if (followTransformObject != null && followTransformObject.IsSpawned)
        {
            followTransformObject.transform.position = newWorldPosition;
        }
    }


    [Rpc(SendTo.Server)]
    private void ReturnFollowTransformNetworkObjectToPoolServerRpc(NetworkObjectReference netObjRef)
    {
        //return the follow transform to object pool here so we dont telport the abiltyi too early

        if (netObjRef.TryGet(out NetworkObject netObj))
        {
            ObjectPoolingManager.ReturnObjectToPool(netObj.gameObject, true);
        }
    }



    [Rpc(SendTo.Owner)]
    public void SetUsedAbilityOwnerRpc(bool val)
    {
        usedAbilityFour = val;
    }


    [Rpc(SendTo.Owner)]
    public void ResetFollowObjectDespawnedOwnerRpc()
    {
        followObjectDespawned = false;
    }


    protected override void OnLerpPositionComplete()
    {
        if (abilityFourObject != null && abilityFourObject.IsSpawned)
        {
            abilityFourObject.GetComponent<AbrahamsFourAbility>().ApplyAbilityDamageInRadiusServerRpc();
            ReturnFollowTransformNetworkObjectToPoolServerRpc(followTransformObject.GetComponent<NetworkObject>());
        }
    }  


    

}
