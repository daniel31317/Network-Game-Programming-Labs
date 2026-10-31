using System;
using Unity.Netcode;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{
    [SerializeField] private GameObject AbilityOnePrefab;

    protected override void UseAbilityOne()
    {
        GameObject abilityone = Instantiate(AbilityOnePrefab, transform.position, playerVisual.transform.rotation);

        if (abilityone.TryGetComponent<MinaOneAbility>(out var abilityScript))
        {
            abilityScript.Initialise(OwnerClientId);
        }

        if (abilityone.TryGetComponent<NetworkObject>(out var netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }
    }
}
