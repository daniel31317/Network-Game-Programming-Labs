using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SevenCharacter : NetworkPlayerCharacter
{
    private bool isCurrentlyBurstFiring = false;
    protected override void HandleShootingInput()
    {
        if (controls.Player.Reload.WasPressedThisFrame())
        {
            RequestReloadServerRpc();
        }

        if (controls.Player.FireWeapon.IsPressed() && !isCurrentlyBurstFiring)
        {

            if (Time.time < nextFireTime)
                return;

            if (CurrentAmmo <= 0)
                return;

            StartCoroutine(StartBurstFireCoroutine());
        }
    }


    private IEnumerator StartBurstFireCoroutine()
    {
        int bulletsToFire = Mathf.Min(CurrentAmmo, 3);
        isCurrentlyBurstFiring = true;

        while(bulletsToFire > 0)
        {
            if (!IsServer)
            {
                Instantiate(predictedProjectilePrefab, firePoint.position, firePoint.rotation);
            }

            RequestFireServerRpc(firePoint.position, firePoint.rotation);

            bulletsToFire--;

            nextFireTime = Time.time + 0.1f;

            yield return new WaitForSeconds(0.1f);
        }

        isCurrentlyBurstFiring = false;
        nextFireTime = Time.time + FireInterval;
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
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            SpawnAbilityFourVisualEveryoneRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }
    }
}
