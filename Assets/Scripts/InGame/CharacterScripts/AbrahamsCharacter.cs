using System.Collections;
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

    private bool followObjectDespawned = false;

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

        if (abilityone.TryGetComponent<AbrahamsOneAbility>(out AbrahamsOneAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            SpawnAbilityOneVisualEveryoneRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

    }


    protected override void UseAbilityTwo()
    {
        base.UseAbilityTwo();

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
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(transform, playerVisual.transform);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            chargeDuration = abilityScript.GetAbilityLifetime();
            SpawnAbilityTwoVisualEveryoneRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime());
        }

        RequestChangeInUsingTwoAbilityServerRpc(true, NetworkManager.Singleton.ServerTime.Time + chargeDuration);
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
            RequestChangeInUsingTwoAbilityServerRpc(false, NetworkManager.Singleton.ServerTime.Time);
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingTwoAbilityServerRpc(bool newValue, double newChargeEndTime)
    {
        usingTwoAbility.Value = newValue;
        chargeEndTime.Value = newChargeEndTime;
    }



    protected override void UseAbilityFour()
    {
        if(usingFourAbility.Value)
            return;

        base.UseAbilityFour();

        SetUsedAbilityOwnerRpc(false);
        ResetFollowObjectDespawnedOwnerRpc();

        Vector3 positionOffset = new Vector3(0.0f, 0.0f, 0.0f);
        Vector3 abilityRotOffset = new Vector3(0, 0, 0);


        Vector3 newPos = transform.position;
        Vector3 newRot = playerVisual.transform.rotation.eulerAngles;

        GameObject abilityfour = Instantiate(AbilityFourPrefab, newPos, Quaternion.Euler(newRot));


        if (abilityfour.TryGetComponent<NetworkObject>(out NetworkObject abilityFourNetObj))
        {
            abilityFourNetObj.Spawn(destroyWithScene: true);
        }


        GameObject followTransform = Instantiate(TransformFollowMouseWorldPosPrefab, newPos, Quaternion.Euler(newRot));


        if (followTransform.TryGetComponent<NetworkObject>(out NetworkObject followNetObj))
        {
            followNetObj.Spawn(destroyWithScene: true);
        }

        SetNetworkObjectsOwnerRpc(followNetObj, abilityFourNetObj);

        //get charge duration so we can charge on the character for the same amount of time
        float chargeDuration = 0;

        if (abilityfour.TryGetComponent<AbrahamsFourAbility>(out AbrahamsFourAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowTransforms(followTransform.transform, (Transform)null);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            chargeDuration = abilityScript.GetAbilityLifetime();
            SpawnAbilityFourVisualEveryoneRpc(newPos, positionOffset, Quaternion.Euler(newRot), abilityRotOffset, abilityScript.GetAbilityLifetime(), followNetObj);
        }

        RequestChangeInUsingFourAbilityServerRpc(true);
    }


    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingFourAbilityServerRpc(bool val)
    {
        usingFourAbility.Value = val;
    }


    [Rpc(SendTo.Everyone)]
    protected override void SpawnAbilityFourVisualEveryoneRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef)
    {
        if (netObjRef.TryGet(out NetworkObject followNetObj))
        {
            GameObject visual = Instantiate(AbilityFourVisualPrefab, spawnPosition, spawnRotation);
            BriefVisual visualData = visual.GetComponent<BriefVisual>();
            visualData.SetLifetime(lifetime);
            visualData.StopAutomaticDestroy();
            abilityFourClientObject = visual;
        }
    }


    [Rpc(SendTo.Owner)]
    private void SetNetworkObjectsOwnerRpc(NetworkObjectReference followTransformNetworkObjectRef, NetworkObjectReference abilityFourNetworkObjectRef)
    {
        if(followTransformNetworkObjectRef.TryGet(out NetworkObject follow))
        {
            followTransformObject = follow;
        }

        if(abilityFourNetworkObjectRef.TryGet(out NetworkObject ability))
        {
            abilityFourObject = ability;
        }
    }


    protected override void Update()
    {
        base.Update();

        if (!IsOwner)
            return;

        if (followTransformObject == null)
            return;

        if (!followTransformObject.IsSpawned)
            return;

        if (followObjectDespawned)
            return;

        if (abilityFourObject == null)
            return;

        if (!usingFourAbility.Value)
            return;

        Vector3 mousePosition = Input.mousePosition;

        if (Camera.main != null)
        {
            mousePosition.z = Mathf.Abs(Camera.main.transform.position.z);
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mousePosition);
            mouseWorldPos.z = 0f; 
            followTransformObject.GetComponent<TransformFollowMouseWorldPos>().SetTransformPositionServerRpc(mouseWorldPos);
            SetAbilityFourClientPositionEveryoneRpc(mouseWorldPos);
        }



        if ((controls.Player.AbilityConfirm.WasPressedThisFrame() || usedAbilityFour))
        {
            RequestChangeInUsingFourAbilityServerRpc(false);

            AbrahamsFourAbility afour = abilityFourObject.GetComponent<AbrahamsFourAbility>();

            afour.SetHasUsedAbilityServerRpc(true);
            afour.StopFollowingTransforms();

            afour.UpdateAbilityLifetimeServerRpc(0.4f);
            UpdateClientVisualLifetimeAbilityFourEveryoneRpc(0.4f);

            StartLerpPositionCoroutineOwnerRpc(followTransformObject.transform.position, 0.3f);
            UpdateIfPlayerCanMoveServerRpc(false);

            RequestChangeInUsingFourAbilityServerRpc(false);

            followTransformObject.gameObject.GetComponent<TransformFollowMouseWorldPos>().RequestDespawnServerRpc();
            followObjectDespawned = true;

        }
    }


    [Rpc(SendTo.Everyone)]
    private void SetAbilityFourClientPositionEveryoneRpc(Vector3 mouseWorldPos)
    {
        abilityFourClientObject.transform.position = mouseWorldPos;
    }

    [Rpc(SendTo.Everyone)]
    private void UpdateClientVisualLifetimeAbilityFourEveryoneRpc(float lifetime)
    {
        BriefVisual visualData = abilityFourClientObject.GetComponent<BriefVisual>();
        visualData.UpdateAbilityLifetime(lifetime);
        visualData.AllowAutoDestroy();
    }


    [Rpc(SendTo.Owner)]
    public void SetUsedAbilityOwnerRpc(bool val)
    {
        usedAbilityFour = val;
    }


    [Rpc(SendTo.Owner)]
    public void ResetFollowObjectDespawnedOwnerRpc()
    {
        followObjectDespawned = false;
    }


    protected override void OnLerpPositionComplete()
    {
        if (abilityFourObject.IsSpawned)
        {
            abilityFourObject.GetComponent<AbrahamsFourAbility>().ApplyAbilityDamageInRadiusServerRpc();
        }
    }  


    

}
