using System;
using UnityEngine;

public class MinaCharacter : NetworkPlayerCharacter
{
    [SerializeField] private GameObject AbilityOnePrefab;

    protected override void UseAbilityOne()
    {
        GameObject abilityone = Instantiate(AbilityOnePrefab);
    }
}
