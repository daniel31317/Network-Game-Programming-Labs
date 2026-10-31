using System;
using Unity.Netcode;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{
    [SerializeField] private GameObject AbilityOnePrefab;
    [SerializeField] private GameObject AbilityTwoPrefab;

    protected override void UseAbilityOne()
    {
        GameObject abilityone = Instantiate(AbilityOnePrefab, transform.position, playerVisual.transform.rotation);


        if (abilityone.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityone.TryGetComponent<MinaOneAbility>(out MinaOneAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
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


}
