using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SevenCharacter : NetworkPlayerCharacter
{
    private bool isCurrentlyBurstFiring = false;
    protected override void HandleShootingInput()
    {
        if (IsPlayerStateActive(PlayerStateFlags.IsReloading))
        {
            UpdateReloadUI();
            return;
        }

        if (controls.Player.Reload.WasPressedThisFrame() && currentAmmoLocal != MaxAmmo.Value)
        {
            reloadEndTimeLocal = Time.time + reloadDuration;

            RequestStartReloadServerRpc();

            return;
        }

        if (controls.Player.FireWeapon.IsPressed() && !isCurrentlyBurstFiring)
        {

            if (Time.time < nextFireTimeLocal)
                return;

            StartCoroutine(StartBurstFireCoroutine());
        }
    }
    /*
     *  protected virtual void HandleShootingInput()
    {
        if (IsPlayerStateActive(PlayerStateFlags.IsReloading))
        {
            UpdateReloadUI();
            return;
        }


        if (controls.Player.Reload.WasPressedThisFrame() && currentAmmoLocal != MaxAmmo.Value)
        {
            reloadEndTimeLocal = Time.time + reloadDuration;

            RequestStartReloadServerRpc();

            return;
        }

        if (controls.Player.FireWeapon.IsPressed())
        {

            if (Time.time < nextFireTimeLocal)
                return;


            nextFireTimeLocal = Time.time + FireInterval;

            if (!IsServer)
            {
                unconfirmedClientShots++;
                currentAmmoLocal--;
                UpdateAmmoUI();

                if (currentAmmoLocal <= 0)
                {
                    reloadEndTimeLocal = Time.time + reloadDuration;

                    RequestStartReloadServerRpc();
                }
            }

            TrailRenderer trail = Instantiate(BulletTrailRenderer, firePoint.position, firePoint.rotation);
            RaycastHit2D hit = Physics2D.Raycast(firePoint.position, firePoint.rotation * Vector2.up, float.MaxValue, BulletTrailLayerMask);

            //local (no delay)
            StartCoroutine(SpawnTrail(trail, hit.point));
            //everyone else
            SpawnBulletTrailNotOwnerRpc(hit.point);

            RequestFireServerRpc(firePoint.position, firePoint.rotation);
        }
    }
     * */


    private IEnumerator StartBurstFireCoroutine()
    {
        int bulletsToFire = Mathf.Min(CurrentAmmo.Value, 3);
        isCurrentlyBurstFiring = true;

        while(bulletsToFire > 0)
        {
            if (currentAmmoLocal <= 0)
            {
                nextFireTimeLocal = Time.time + FireInterval;
                break;
            }


            if(Time.time < nextFireTimeLocal)
            {
                yield return null;
                continue;
            }

            if (!IsServer)
            {
                unconfirmedClientShots++;
                currentAmmoLocal--;
                UpdateAmmoUI();

                if (currentAmmoLocal <= 0)
                {
                    reloadEndTimeLocal = Time.time + reloadDuration;

                    RequestStartReloadServerRpc();
                }
            }

            //if we are either on the last bullet of the burst or have run out of bullets then we set interval to the normal fire interval
            float burstInterval = (bulletsToFire > 1 && currentAmmoLocal > 0) ? 0.1f : FireInterval;

            GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, firePoint.position, firePoint.rotation);
            TrailRenderer trail = temp.GetComponent<TrailRenderer>();
            RaycastHit2D hit = Physics2D.Raycast(firePoint.position, firePoint.rotation * Vector2.up, float.MaxValue, BulletTrailLayerMask);

            //local (no delay)
            StartCoroutine(SpawnTrail(trail, hit.point));
            //everyone else
            SpawnBulletTrailNotOwnerRpc(hit.point);

            RequestBurstFireServerRpc(firePoint.position, firePoint.rotation, burstInterval);

            bulletsToFire--;
            nextFireTimeLocal = Time.time + burstInterval;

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

        GameObject abilityone = Instantiate(AbilityOnePrefab, newPos, Quaternion.Euler(newRot));


        if (abilityone.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityone.TryGetComponent<SevenOneAbility>(out SevenOneAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetStartPositionAndRotation(newPos, newRot);
        }
    }



    protected override void UseAbilityFour()
    {
        base.UseAbilityFour();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityfour = Instantiate(AbilityFourPrefab, newPos, Quaternion.Euler(newRot));


        if (abilityfour.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityfour.TryGetComponent<SevenFourAbility>(out SevenFourAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }
    }
}
