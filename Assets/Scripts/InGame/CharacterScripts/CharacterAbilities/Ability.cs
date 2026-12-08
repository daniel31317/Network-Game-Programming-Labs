using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class Ability : PooledNetworkObject
{
    [SerializeField] protected NetworkVariable<ulong> followNetworkObjectId = new NetworkVariable<ulong>();
    [SerializeField] protected NetworkVariable<bool> usesPlayerVisualForFollowRotation = new NetworkVariable<bool>(false);
    [SerializeField] protected NetworkVariable<ulong> shooterClientId = new NetworkVariable<ulong>();
    [SerializeField] protected NetworkVariable<bool> followingSomething = new NetworkVariable<bool>(false);
    [SerializeField] protected NetworkVariable<Vector2> serverPosition = new NetworkVariable<Vector2>(Vector2.zero);
    protected NetworkPlayerCharacter shooter;

    [SerializeField] protected float abilityLifetime = 1f;
    [SerializeField] protected int abilityDamage = 100;
    [SerializeField] protected float abilityRange = 5f;


    [Header("Interest Management")]
    protected ZoneIndex lastZoneIndex;
    [SerializeField] protected bool hasExtraZoneIndexSize = false;
    [SerializeField] protected Vector2Int zoneSize = Vector2Int.zero;

    protected double abilityDespawnTime;

    protected Transform positionFollowTransform = null;
    protected bool positionFollowTransformWasNullLastFrame = true;
    protected Transform rotationFollowTransform = null;

    private NetworkVariable<Vector3> positionOffset = new NetworkVariable<Vector3>(Vector3.zero);
    private NetworkVariable<Vector3> rotationOffset = new NetworkVariable<Vector3>(Vector3.zero);

    protected Collider2D serverCollider;


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        NetworkObject.CheckObjectVisibility = IsVisbleToClient;

        if (IsServer)
        {
            abilityDespawnTime = Time.time + abilityLifetime;

            lastZoneIndex = ZoneIndex.WorldPosToZoneIndex(transform.position);

            //if big ability make it bigger in interest manager
            if(hasExtraZoneIndexSize)
            {
                InterestManager.instance.SetInitialNetworkObjectWithExtraRangeZone(NetworkObject, lastZoneIndex, zoneSize);
            }
            else
            {
                InterestManager.instance.SetInitialNetworkObjectZone(NetworkObject, lastZoneIndex);
            }

            serverPosition.Value = (Vector2)transform.position;

        }

        serverCollider = GetComponent<Collider2D>();

        if (serverCollider != null)
        {
            serverCollider.enabled = IsServer;
        }

        Debug.Log("Network Spawned Ability");

        StartCoroutine(SetFollowPositionsCoroutine(followNetworkObjectId.Value, usesPlayerVisualForFollowRotation.Value));
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        NetworkObject.CheckObjectVisibility = null;
    }


    public virtual void InitialiseAbility(ulong clientId)
    {
        if (!IsServer)
            return; 

        shooterClientId.Value = clientId;
        shooter = FindShooter();
        UseAbility();
        abilityDespawnTime = Time.time + abilityLifetime;
    }

    private bool IsVisbleToClient(ulong clientId)
    {
        if(hasExtraZoneIndexSize)
        {
            return InterestManager.instance.IsObjectVisibleToClientWithExtraRange(NetworkObject, clientId, zoneSize);
        }

        return InterestManager.instance.IsObjectVisibleToClient(NetworkObject, clientId);
    }



    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        ApplyDamageToCollider(collision);
    }
    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (!IsServer)
            return;

        ApplyDamageToColliderOverTime(collision);
    }
    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsServer)
            return;
    }



    protected virtual bool ApplyDamageToCollider(Collider2D collision)
    {
        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId.Value && target.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                target.TakeDamage(abilityDamage, shooter);

                return true;
            }
        }


        NetworkMinion minion = collision.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                minion.TakeDamage(abilityDamage, shooter);
            }

            return true;
        }


        NetworkTower tower = collision.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                tower.TakeDamage(abilityDamage, shooter);
            }

            return true;
        }


        return false;
    }


    protected virtual bool ApplyDamageToColliderOverTime(Collider2D collision)
    {
        //player
        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId.Value && target.GetPlayerTeam() != shooter.GetPlayerTeam())
            {
                target.TakeDamage(abilityDamage * Time.fixedDeltaTime, shooter);

                return true;
            }
        }


        NetworkMinion minion = collision.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                minion.TakeDamage(abilityDamage * Time.fixedDeltaTime, shooter);
            }

            return true;
        }


        NetworkTower tower = collision.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                tower.TakeDamage(abilityDamage * Time.fixedDeltaTime, shooter);
            }

            return true;
        }

        return false;
    }


    protected virtual void Update()
    {
        //add time to the despawn time so it keep tracking correctly
        if (PauseManager.instance.GetPausedStatus())
        {
            abilityDespawnTime += Time.deltaTime;
            return;
        }

        if (IsPooled.Value && IsServer)
        {
            UpdateZoneIndex();
            return;
        }

        if (IsPooled.Value)
            return;


        //follow pos
        if (positionFollowTransform != null)
        {
            Vector3 offset = Vector3.zero;

            if(rotationFollowTransform != null)
            {
                offset = rotationFollowTransform.up * positionOffset.Value.y;
            }

            transform.position = positionFollowTransform.position + offset;

            positionFollowTransformWasNullLastFrame = false;
        }
        else if(followingSomething.Value && hasExtraZoneIndexSize)
        {
            Debug.Log("Using Server Position");
            transform.position = new Vector3(serverPosition.Value.x, serverPosition.Value.y, transform.position.z);
        }


        if(!positionFollowTransformWasNullLastFrame && positionFollowTransform == null)
        {
            StartCoroutine(SetFollowPositionsCoroutine(followNetworkObjectId.Value, usesPlayerVisualForFollowRotation.Value));

            positionFollowTransformWasNullLastFrame = true;


        }



        if (rotationFollowTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationFollowTransform.localRotation.eulerAngles + rotationOffset.Value);
        }






        if (!IsServer)
            return;

        if(hasExtraZoneIndexSize)
        {
            serverPosition.Value = (Vector2)transform.position;
        }
       

        UpdateZoneIndex();

        bool shooterDisconnected = shooter.IsPlayerStateActive(NetworkPlayerCharacter.PlayerStateFlags.IsDisconnected);

        if ((Time.time >= abilityDespawnTime && DespawnAbility()) || shooterDisconnected || !shooter.GetIsAlive())
        {
            AbilityDespawn();
            ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
        }


    }



    protected void UpdateZoneIndex()
    {
        ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(transform.position);
        
        if (currentZone != lastZoneIndex)
        {
            if (hasExtraZoneIndexSize)
            {
                InterestManager.instance.UpdateNetworkObjectZoneIndexWithExtraRange(NetworkObject, lastZoneIndex, currentZone, zoneSize);
            }
            else
            {
                InterestManager.instance.UpdateNetworkObjectZoneIndex(NetworkObject, lastZoneIndex, currentZone);
            }
   

            lastZoneIndex = currentZone;
        }
    }

    protected virtual void FixedUpdate()
    {

    }

    protected virtual NetworkPlayerCharacter FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(shooterClientId.Value, out NetworkClient client))
            return null;
        if (client.PlayerObject == null)
            return null;
        return client.PlayerObject.GetComponent<NetworkPlayerCharacter>();
    }


    protected virtual void UseAbility()
    {

    }

    protected virtual void AbilityDespawn()
    {
        if (!IsServer)
            return;

        if(!GetComponent<NetworkTransform>())
        {
            TeleportLocalTransformNotServerRpc();
        }
    }

    [Rpc(SendTo.NotServer)]
    private void TeleportLocalTransformNotServerRpc()
    {
        transform.position = new Vector3(1000, 1000, 1000);
    }

    protected virtual bool DespawnAbility()
    {
        return true;
    }

    public float GetAbilityLifetime()
    {
        return abilityLifetime;
    }

    public void StopFollowingTransforms()
    {
        positionFollowTransform = null;
        rotationFollowTransform = null;
    }


    public void SetStartPositionAndRotation(Vector3 pos, Vector3 rot)
    {
        transform.position = pos;
        transform.rotation = Quaternion.Euler(rot);
    }

    public virtual void SetFollowNetworkObjectId(ulong NetworkObjectId, bool usesPLayerVisual = false)
    {
        if(!IsServer) 
            return;

        followNetworkObjectId.Value = NetworkObjectId;
        followingSomething.Value = true;
        usesPlayerVisualForFollowRotation.Value = usesPLayerVisual;
        SetFollowPositionsEveryoneRpc(NetworkObjectId, usesPLayerVisual);
    }

    public void DontFollowAnything()
    {
        if (!IsServer)
            return;

        followingSomething.Value = false;
    }


    [Rpc(SendTo.Everyone)]
    private void SetFollowPositionsEveryoneRpc(ulong NetworkObjectId, bool usesRotation)
    {
        StartCoroutine(SetFollowPositionsCoroutine(NetworkObjectId, usesRotation));
    }



    //delay until netowrk object id gets a network object
    //this is mainly for bigger objects that get interested managed early and dont know who the player is 
    //but serves the same purpose for small objects
    private IEnumerator SetFollowPositionsCoroutine(ulong NetworkObjectId, bool usesRotation)
    {
        Debug.Log("Coroutine started");
        NetworkObject playerNetObj;

        while(!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(NetworkObjectId, out playerNetObj))
        {
            if (IsPooled.Value)
                yield break;


            yield return null;
        }

        Debug.Log("Follow transform set");
        positionFollowTransform = playerNetObj.transform;

        if (usesRotation)
        {
            NetworkPlayerCharacter p = playerNetObj.GetComponent<NetworkPlayerCharacter>();

            if (p != null)
            {
                rotationFollowTransform = p.GetPlayerVisualTransform();
            }
            
        }
        else
        {
            rotationFollowTransform = playerNetObj.transform;
        }

    }


    public virtual void SetFollowOffsets(Vector3 posOffset, Vector3 rotOffset)
    {
        if (!IsServer)
            return;

        positionOffset.Value = posOffset;
        rotationOffset.Value = rotOffset;
    }

}
