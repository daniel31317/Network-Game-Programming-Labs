using Unity.Netcode;
using UnityEngine;

public class AbrahamsCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    private bool usingTwoAbility;

    [SerializeField] private float chargeSpeed = 10f;
    [SerializeField] private float chargeDuration = 4f;

    private double chargeEndTime;


    protected override void UseAbilityOne()
    {
        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityone = Instantiate(AbilityOnePrefab, newPos, Quaternion.Euler(newRot));


        if (abilityone.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        if (abilityone.TryGetComponent<AbrahamsOneAbility>(out AbrahamsOneAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            SpawnAbilityOneVisualClientRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

    }


    protected override void UseAbilityTwo()
    {
        usingTwoAbility = true;
        chargeEndTime = NetworkManager.Singleton.ServerTime.Time + chargeDuration;
    }


    //override some things if using ability 2 to charge
    protected override void HandlePlayerMovement()
    {
        if(!usingTwoAbility)
        {
            base.HandlePlayerMovement();
        }
        else
        {
            float speed = chargeSpeed;

            rb.linearVelocity = playerVisual.transform.up * speed;
        }

        if(NetworkManager.Singleton.ServerTime.Time > chargeEndTime)
        {
            usingTwoAbility = false;
        }
    }
}
