using System;
using Unity.Netcode;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{


    protected override void UseAbilityOne()
    {
        Vector3 positionOffset = new Vector3(0, 3.4f, 0.0f);

        Vector3 abilityRotOffset = new Vector3(0, 0, 180);
        Vector3 abilityPositionOffset = playerVisual.transform.up * 3.4f;

        Vector3 newPos = transform.position + abilityPositionOffset;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles + abilityRotOffset;

        GameObject abilityone = Instantiate(AbilityOnePrefab, newPos, Quaternion.Euler(newRot));


        if (abilityone.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityone.TryGetComponent<MinaOneAbility>(out MinaOneAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            SpawnAbilityOneVisualClientRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

    }


    protected override void UseAbilityTwo()
    {
        GameObject abilitytwo = Instantiate(AbilityTwoPrefab, transform.position, playerVisual.transform.rotation);


        if (abilitytwo.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilitytwo.TryGetComponent<MinaTwoAbility>(out MinaTwoAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
        }

    }


    //ability 3 is a passive for gun
    protected override NetworkObject FireWeapon(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        NetworkObject projectile = base.FireWeapon(spawnPosition, spawnRotation);

        if (projectile != null)
        {
            if(projectile.TryGetComponent<NetworkProjectile>(out NetworkProjectile np))
            {
                np.ApplyDebuff(typeof(MinaThreeAbility));
                np.SetHoming(10, 500);
            }
        }
            
        return projectile;
    }


    protected override void UseAbilityFour()
    {
        Vector3 positionOffset = new Vector3(0, 3.4f, 0.0f);

        Vector3 abilityRotOffset = new Vector3(0, 0, 180);
        Vector3 abilityPositionOffset = playerVisual.transform.up * positionOffset.y;

        Vector3 newPos = transform.position + abilityPositionOffset;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles + abilityRotOffset;

        GameObject abilityfour = Instantiate(AbilityFourPrefab, newPos, Quaternion.Euler(newRot));


        if (abilityfour.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityfour.TryGetComponent<MinaFourAbility>(out MinaFourAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            SpawnAbilityFourVisualClientRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

    }






}
