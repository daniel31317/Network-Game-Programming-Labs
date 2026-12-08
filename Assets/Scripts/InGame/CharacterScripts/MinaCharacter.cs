using System;
using Unity.Netcode;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    [SerializeField] private float MinaTwoAbilityRange = 5f;

    //extra projectiles for 4 ability every time the 3 ability is completed
    private int amountOfThreeAbilitiesApplied = 0;

    protected override void UseAbilityOne()
    {
        base.UseAbilityOne();

        Vector3 positionOffset = new Vector3(0, 3.4f, 0.0f);

        Vector3 abilityRotOffset = new Vector3(0, 0, 180);
        Vector3 abilityPositionOffset = playerVisual.transform.up * 3.4f;

        Vector3 newPos = transform.position + abilityPositionOffset;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles + abilityRotOffset;

        GameObject abilityone = ObjectPoolingManager.InstantiatePooledObject(AbilityOnePrefab, newPos, Quaternion.Euler(newRot),true);

        if (abilityone == null)
            return;

        if (abilityone.TryGetComponent<MinaOneAbility>(out MinaOneAbility abilityScript))
        {
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId, true);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

    }


    protected override void UseAbilityTwo()
    {
        base.UseAbilityTwo();
        canRequestLerp = true;
        requestedLerpDuration = 0.1f;
        StartLerpPositionCoroutineOwnerRpc(transform.position + (playerVisual.transform.up * MinaTwoAbilityRange), 0.1f);
    }


    //ability 3 is a passive for gun
    [Rpc(SendTo.Server)]
    protected override void RequestFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, int mask)
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < serverNextFireTime || CurrentAmmo.Value <= 0)
            return;

        if (serverIsGunHitscan)
        {
            FireHitscanWeapon(spawnPosition, spawnRotation, typeof(MinaThreeAbility));
            RaycastHit2D hit = Physics2D.Raycast(spawnPosition, spawnRotation * Vector2.up, float.MaxValue, mask);
            SpawnBulletTrailNotOwnerRpc(hit.point, RpcTarget.Not(OwnerClientId, RpcTargetUse.Temp));
            return;
        }
        FireProjectileWeapon(spawnPosition, spawnRotation, typeof(MinaThreeAbility));
    }


    protected override void UseAbilityFour()
    {
        base.UseAbilityFour();

        Vector3 positionOffset = new Vector3(0, 3.4f, 0.0f);

        Vector3 abilityRotOffset = new Vector3(0, 0, 180);
        Vector3 abilityPositionOffset = playerVisual.transform.up * positionOffset.y;

        Vector3 newPos = transform.position + abilityPositionOffset;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles + abilityRotOffset;

        GameObject abilityfour = ObjectPoolingManager.InstantiatePooledObject(AbilityFourPrefab, newPos, Quaternion.Euler(newRot), true);

        if (abilityfour == null)
            return;

        if (abilityfour.TryGetComponent<MinaFourAbility>(out MinaFourAbility abilityScript))
        {
            //we have to do this line before
            abilityScript.AddAmountOfProjectiles(amountOfThreeAbilitiesApplied);
            abilityScript.InitialiseAbility(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId, true);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

    }



    public void AddThreeAbilityStack()
    {
        amountOfThreeAbilitiesApplied += 2;
    }





}
