using System;
using Unity.Netcode;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{
    [SerializeField] private GameObject AbilityOnePrefab;
    [SerializeField] private GameObject AbilityOneVisualPrefab;
    [SerializeField] private GameObject AbilityTwoPrefab;

    protected override void UseAbilityOne()
    {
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
            SpawnAbilityOneVisualClientRpc(newPos, abilityPositionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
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


    [Rpc(SendTo.Everyone)]
    private void SpawnAbilityOneVisualClientRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime)
    {
        GameObject visual = Instantiate(AbilityOneVisualPrefab, spawnPosition, spawnRotation);
        BriefVisual visualData = visual.GetComponent<BriefVisual>();
        visualData.SetTransformPositonPoint(transform, posOffset);
        visualData.SetTransformRotationPoint(playerVisual.transform, rotOffset);
        visualData.SetLifetime(lifetime);
    }


}
