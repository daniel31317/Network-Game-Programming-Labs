using System;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;

public class Ability : PooledNetworkObject
{
    [SerializeField] protected NetworkVariable<ulong> followNetworkObjectId = new NetworkVariable<ulong>();
    [SerializeField] protected NetworkVariable<ulong> shooterClientId = new NetworkVariable<ulong>();
    [SerializeField] protected NetworkVariable<bool> usesPlayerVisualForFollowRotation = new NetworkVariable<bool>(false);
    [SerializeField] protected NetworkVariable<bool> followingSomething = new NetworkVariable<bool>(false);
    protected NetworkPlayerCharacter shooter;

    [SerializeField] protected float abilityLifetime = 1f;
    [SerializeField] protected int abilityDamage = 100;
    [SerializeField] protected float abilityRange = 5f;

    protected double abilityDespawnTime;

    protected Transform positionFollowTransform = null;
    protected Transform rotationFollowTransform = null;

    private NetworkVariable<Vector3> positionOffset = new NetworkVariable<Vector3>(Vector3.zero);
    private NetworkVariable<Vector3> rotationOffset = new NetworkVariable<Vector3>(Vector3.zero);

    protected Collider2D serverCollider;


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            abilityDespawnTime = Time.time + abilityLifetime;
        }

        serverCollider = GetComponent<Collider2D>();

        if (serverCollider != null)
        {
            serverCollider.enabled = IsServer;
        }
    }

    protected override void OnIsPooledValueChange(bool prevVal, bool newVal)
    {
        base.OnIsPooledValueChange(prevVal, newVal);

        //since the visuals are client controlled we teleprot it away
        if(newVal)
        {
            transform.position = new Vector3(1000, 1000, 1000);
        }
        //reset abiltiy time if pulled out of pool
        else if(IsServer)
        {       
            abilityDespawnTime = Time.time + abilityLifetime;
        }
    }


    [Rpc(SendTo.Server)]
    public virtual void InitialiseAbilityServerRpc(ulong clientId)
    {
        shooterClientId.Value = clientId;
        shooter = FindShooter();
        UseAbility();
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        ApplyDamageToCollider(collision);
    }
    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        ApplyDamageToCollider(collision);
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
                target.TakeDamage(abilityDamage * Time.deltaTime, shooter);

                return true;
            }
        }


        NetworkMinion minion = collision.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                minion.TakeDamage(abilityDamage * Time.deltaTime, shooter);
            }

            return true;
        }


        NetworkTower tower = collision.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                tower.TakeDamage(abilityDamage * Time.deltaTime, shooter);
            }

            return true;
        }

        return false;
    }


    protected virtual void Update()
    {
        if (IsPooled.Value)
            return;

        if(followingSomething.Value && (positionFollowTransform == null || rotationFollowTransform == null) && followNetworkObjectId.Value != 0)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(followNetworkObjectId.Value, out NetworkObject playerNetObj))
            {
                positionFollowTransform = playerNetObj.transform;

                if (usesPlayerVisualForFollowRotation.Value)
                {
                    if (NetworkManager.Singleton.ConnectedClients.TryGetValue(shooterClientId.Value, out NetworkClient client))
                    {
                        NetworkPlayerCharacter p = client.PlayerObject.GetComponent<NetworkPlayerCharacter>();

                        if (p != null)
                        {
                            rotationFollowTransform = p.GetPlayerVisualTransform();
                        }
                    }
                }
                else
                {
                    rotationFollowTransform = playerNetObj.transform;
                }
            }
        }


        if (positionFollowTransform != null)
        {
            Vector3 offset = Vector3.zero;

            if(rotationFollowTransform != null)
            {
                offset = rotationFollowTransform.up * positionOffset.Value.y;
            }

            transform.position = positionFollowTransform.position + offset;
        }


        if (rotationFollowTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationFollowTransform.localRotation.eulerAngles + rotationOffset.Value);
        }


        if (!IsServer)
            return;

        if (Time.time >= abilityDespawnTime)
        {
            if(DespawnAbility())
            {
                NetworkObjectPoolingManager.instance.ReturnNetworkObjectToPool(gameObject);
            }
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

    [Rpc(SendTo.Server)]
    public void UpdateAbilityLifetimeServerRpc(float newLifetime)
    {
        abilityDespawnTime = Time.time + newLifetime;
    }

    public virtual void SetFollowNetworkObjectId(ulong NetworkObjectId)
    {
        if(!IsServer) 
            return;

        followNetworkObjectId.Value = NetworkObjectId;
        followingSomething.Value = true;
    }

    public virtual void DontFollowAnything()
    {

    }


    public virtual void SetFollowNetworkObjectId(ulong NetworkObjectId, bool usesPLayerVisual)
    {
        if(!IsServer) 
            return;

        followNetworkObjectId.Value = NetworkObjectId;
        usesPlayerVisualForFollowRotation.Value = usesPLayerVisual;
        followingSomething.Value = true;
    }

    public virtual void SetFollowOffsets(Vector3 posOffset, Vector3 rotOffset)
    {
        if (!IsServer)
            return;

        positionOffset.Value = posOffset;
        rotationOffset.Value = rotOffset;
    }

}
