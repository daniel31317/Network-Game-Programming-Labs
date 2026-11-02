using Unity.Netcode;
using UnityEngine;

public class AbrahamsCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    private NetworkVariable<bool> usingTwoAbility = new NetworkVariable<bool>(false);
    private NetworkVariable<double> chargeEndTime = new NetworkVariable<double>(0);

    [SerializeField] private float chargeSpeed = 10f;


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
        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityone = Instantiate(AbilityTwoPrefab, newPos, Quaternion.Euler(newRot));


        if (abilityone.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn(destroyWithScene: true);
        }

        //get charge duration so we can charge on the character for the same amount of time
        float chargeDuration = 0;

        if (abilityone.TryGetComponent<AbrahamsTwoAbility>(out AbrahamsTwoAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            chargeDuration = abilityScript.GetAbilityLifetime();
            SpawnAbilityTwoVisualClientRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

        RequestChangeInUsingTwoAbilityRpc(true, NetworkManager.Singleton.ServerTime.Time + chargeDuration);
    }





    //override some things if using ability 2 to charge
    protected override void HandlePlayerMovement()
    {
        if(!usingTwoAbility.Value)
        {
            base.HandlePlayerMovement();
        }
        else
        {
            float speed = chargeSpeed;

            rb.linearVelocity = playerVisual.transform.up * speed;
        }

        if (NetworkManager.Singleton.ServerTime.Time >= chargeEndTime.Value && usingTwoAbility.Value)
        {
            RequestChangeInUsingTwoAbilityRpc(false, NetworkManager.Singleton.ServerTime.Time);
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingTwoAbilityRpc(bool newValue, double newChargeEndTime)
    {
        usingTwoAbility.Value = newValue;
        chargeEndTime.Value = newChargeEndTime;
    }


}
