using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class AbrahamsCharacter : NetworkPlayerCharacter
{

    [Header("Extra Required Information")]
    private NetworkVariable<bool> usingTwoAbility = new NetworkVariable<bool>(false);
    private NetworkVariable<bool> usingFourAbility = new NetworkVariable<bool>(false);
    private float chargeEndTimeServer = 0.0f;
    private float chargeDuration = 0.0f;

    [SerializeField] private GameObject TransformFollowMouseWorldPosPrefab;

    [SerializeField] private float chargeSpeed = 10f;
    private NetworkObject followTransformObject;
    private NetworkObject abilityFourObject;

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
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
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


        if (abilityone.TryGetComponent<AbrahamsTwoAbility>(out AbrahamsTwoAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(GetComponent<NetworkObject>().NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
            chargeDuration = abilityScript.GetAbilityLifetime();
        }


        usingTwoAbility.Value = true;
        chargeEndTimeServer = Time.time + (chargeDuration * 0.95f);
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


    }



    protected override void ServerUpdate()
    {
        base.ServerUpdate();

        if (!IsServer)
            return;

        if (Time.time >= chargeEndTimeServer && usingTwoAbility.Value)
        {
            usingTwoAbility.Value = false;
        }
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
            followNetObj.SpawnWithOwnership(OwnerClientId, destroyWithScene: true);
        }

        SetNetworkObjectsOwnerRpc(followNetObj, abilityFourNetObj);

        if (abilityfour.TryGetComponent<AbrahamsFourAbility>(out AbrahamsFourAbility abilityScript))
        {
            abilityScript.InitialiseAbilityServerRpc(OwnerClientId);
            abilityScript.SetFollowNetworkObjectId(followNetObj.NetworkObjectId);
            abilityScript.SetFollowOffsets(positionOffset, abilityRotOffset);
        }

        usingFourAbility.Value = true;
    }


    [Rpc(SendTo.Server)]
    private void RequestChangeInUsingFourAbilityServerRpc(bool val)
    {
        usingFourAbility.Value = val;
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
            followTransformObject.transform.position = mouseWorldPos;
            UpdateFollowObjectPositionServerRpc(mouseWorldPos);
        }



        if ((controls.Player.AbilityConfirm.WasPressedThisFrame() || usedAbilityFour))
        {
            RequestChangeInUsingFourAbilityServerRpc(false);

            AbrahamsFourAbility afour = abilityFourObject.GetComponent<AbrahamsFourAbility>();

            afour.SetHasUsedAbilityServerRpc(true);
            afour.StopFollowingTransforms();

            afour.UpdateAbilityLifetimeServerRpc(0.4f);

            StartLerpPositionCoroutineOwnerRpc(followTransformObject.transform.position, 0.3f);
            UpdateIfPlayerCanMoveServerRpc(false);

            followTransformObject.gameObject.GetComponent<TransformFollowMouseWorldPos>().RequestDespawnServerRpc();
            followObjectDespawned = true;

        }
    }

    [Rpc(SendTo.Server)]
    private void UpdateFollowObjectPositionServerRpc(Vector3 newWorldPosition)
    {
        if (followTransformObject != null && followTransformObject.IsSpawned)
        {
            followTransformObject.transform.position = newWorldPosition;
        }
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
        if (abilityFourObject != null && abilityFourObject.IsSpawned)
        {
            abilityFourObject.GetComponent<AbrahamsFourAbility>().ApplyAbilityDamageInRadiusServerRpc();
        }
    }  


    

}
