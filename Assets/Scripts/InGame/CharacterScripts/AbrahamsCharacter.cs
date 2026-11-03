using Unity.Netcode;
using UnityEngine;

public class AbrahamsCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    private NetworkVariable<bool> usingTwoAbility = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> usingFourAbility = new NetworkVariable<bool>(false);
    private NetworkVariable<double> chargeEndTime = new NetworkVariable<double>(0);

    [SerializeField] private GameObject TransformFollowMouseWorldPosPrefab;

    [SerializeField] private float chargeSpeed = 10f;
    private NetworkObject followTransformObject;
    private NetworkObject abilityFourObject;
    private GameObject abilityFourClientObject;

    private bool usedAbilityFour = false;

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



    protected override void UseAbilityFour()
    {
        usedAbilityFour = false;

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityfour = Instantiate(AbilityFourPrefab, newPos, Quaternion.Euler(newRot));


        if (abilityfour.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            abilityFourObject = netObj;
            abilityFourObject.Spawn(destroyWithScene: true);
        }


        GameObject followTransform = Instantiate(TransformFollowMouseWorldPosPrefab, newPos, Quaternion.Euler(newRot));


        if (followTransform.TryGetComponent<NetworkObject>(out NetworkObject followNetObj))
        {
            followTransformObject = followNetObj;
            followTransformObject.Spawn(destroyWithScene: true);
        }

        //get charge duration so we can charge on the character for the same amount of time
        float chargeDuration = 0;

        if (abilityfour.TryGetComponent<AbrahamsFourAbility>(out AbrahamsFourAbility abilityScript))
        {
            abilityScript.InitialiseAbilityRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(followTransform.transform, (Transform)null);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            abilityScript.SetIsDetectingRpc(false);
            chargeDuration = abilityScript.GetAbilityLifetime();
            SpawnAbilityFourVisualClientRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime(), followTransformObject);
        }

        RequestChangeInUsingFourAbilityRpc(true);
    }


    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingFourAbilityRpc(bool val)
    {
        usingFourAbility.Value = val;
    }


    [Rpc(SendTo.Everyone)]
    protected override void SpawnAbilityFourVisualClientRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef)
    {
        if (netObjRef.TryGet(out NetworkObject followNetObj))
        {
            GameObject visual = Instantiate(AbilityFourVisualPrefab, spawnPosition, spawnRotation);
            BriefVisual visualData = visual.GetComponent<BriefVisual>();
            visualData.SetTransformPositonPoint(followNetObj.transform, posOffset);
            visualData.SetTransformRotationPoint(followNetObj.transform, rotOffset);
            visualData.SetLifetime(lifetime);
            visualData.StopAutomaticDestroy();
            abilityFourClientObject = visual;
        }
    }


    protected override void Update()
    {
        base.Update();

        if (!IsOwner)
            return;

        if (followTransformObject != null && usingFourAbility.Value)
        {
            followTransformObject.GetComponent<TransformFollowMouseWorldPos>().SetTransformPositionRpc(Input.mousePosition);
        }



        if (abilityFourObject != null && followTransformObject != null && followTransformObject.IsSpawned && (controls.Player.AbilityConfirm.IsPressed() || usedAbilityFour))
        {
            usingFourAbility.Value = false;

            abilityFourObject.GetComponent<AbrahamsFourAbility>().SetIsDetectingRpc(true);
            abilityFourObject.GetComponent<AbrahamsFourAbility>().StopFollowingTransforms();
            abilityFourObject.GetComponent<AbrahamsFourAbility>().UpdateAbilityLifetime(0.5f);
            abilityFourObject.GetComponent<AbrahamsFourAbility>().SetHasUsedAbilityRpc(true);

            UpdateClientVisualLifetimeAbilityFourClientRpc(0.5f);

            RequestTeleportPlayerRpc(abilityFourObject.transform.position);

            followTransformObject.Despawn();

            followTransformObject = null;
            abilityFourObject = null;
        }
    }


    [Rpc(SendTo.Everyone)]
    private void UpdateClientVisualLifetimeAbilityFourClientRpc(float lifetime)
    {
        BriefVisual visualData = abilityFourClientObject.GetComponent<BriefVisual>();
        visualData.UpdateAbilityLifetime(lifetime);
        visualData.AllowAutoDestroy();
    }


    [Rpc(SendTo.Owner)]
    public void UseAbiltiyFourClientRpc()
    {
        usedAbilityFour = true;
    }

}
