using System;

using Unity.Netcode;
using UnityEngine;

public class NetworkProjectile : PooledNetworkObject
{

    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;
    private float damage = 10;

    private ulong shooterClientId;
    private NetworkPlayerCharacter shooter;
    private float despawnTime;

    private Type debuffType = null;

    private bool isHoming = false;
    private float homingDistance = 0f;
    private float homingRotationSpeed = 0f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    public override void OnNetworkSpawn()
    {


    }


    public void Initialise(ulong clientId, float bulletDamage)
    {
        if (!IsServer)
            return;

        despawnTime = Time.time + lifetime;
        shooterClientId = clientId;
        shooter = FindShooter();
        damage = bulletDamage;
        isHoming = false;
        debuffType = null;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }


    private void Update()
    {
        if (!IsServer)
        {
            sr.enabled = false;
            return;
        }


        if (IsPooled.Value)
        {
            return;
        }

        if (PauseManager.instance.GetPausedStatus())
        {
            despawnTime += Time.deltaTime;
            return;
        }

        if (Time.time >= despawnTime) 
        {
            if (!NetworkObject.IsSpawned)
                return;

            ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
        }
    }

    private void FixedUpdate()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (!IsServer) 
            return;


        if (isHoming)
        {
            Transform homingTarget = GetClosestEnemyPlayerTransform();

            if (homingTarget != null)
            {
                Vector2 direction = (Vector2)(homingTarget.position - transform.position);
                direction.Normalize();
                float rotateAmount = Vector3.Cross(direction, transform.up).z;
                rb.angularVelocity = -rotateAmount * homingRotationSpeed;
            }
            else
            {
                rb.angularVelocity = 0f;
            }
        }

        rb.MovePosition(rb.position + (Vector2)transform.up * speed * Time.fixedDeltaTime);
    }


    public void ApplyDebuff(Type type)
    {
        if (type != null && typeof(Debuff).IsAssignableFrom(type))
        {
            debuffType = type;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer)
            return;


        //players
        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId)
            {

                if(target.GetPlayerTeam() != shooter.GetPlayerTeam())
                {
                    //target is killed
                    if (target.TakeDamage(damage, shooter))
                    {

                        if (shooter != null)
                        {
                            //shooter.AddScore(1);
                        }
                    }


                    ApplyDebuffOnHit(other);

                    if (!NetworkObject.IsSpawned)
                        return;

                    ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
                }
            }
        }


        NetworkMinion minion = other.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                //tower is killed
                if (minion.TakeDamage(damage, shooter))
                {

                    if (shooter != null)
                    {
                        //shooter.AddScore(1);
                    }
                }


                ApplyDebuffOnHit(other);

                if (!NetworkObject.IsSpawned)
                    return;

                ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
            }

        }



        NetworkTower tower = other.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if(tower.GetTeam() != shooter.GetPlayerTeam())
            {
                //tower is killed
                if (tower.TakeDamage(damage, shooter))
                {

                    if (shooter != null)
                    {
                        //shooter.AddScore(1);
                    }
                }


                ApplyDebuffOnHit(other);

                if (!NetworkObject.IsSpawned)
                    return;

                ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
            }

        }
    }


    private void ApplyDebuffOnHit(Collider2D other)
    {
        if (debuffType == null)
            return;

        if (other.gameObject.TryGetComponent(debuffType, out Component component))
        {
            Debuff d = component as Debuff;
            if (d != null)
            {
                d.ApplyDebuff(shooterClientId);
            }
        }
        else
        {
            Component appliedDebuff = other.gameObject.AddComponent(debuffType);

            Debuff d = appliedDebuff as Debuff;

            if (d != null)
            {
                d.ApplyDebuff(shooterClientId);
            }
        }

        
    }

    private Transform GetClosestEnemyPlayerTransform()
    {
        float closestDistance = homingDistance;
        Transform closestPlayer = null;

        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (shooter == null)
                return null;

            if (clientId == shooterClientId)
                continue;

            if (!NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject)
                continue;


            NetworkObject client = NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject;

            if (!client.TryGetComponent(out NetworkPlayerCharacter npc))
                continue;

            if (npc.GetPlayerTeam() == shooter.GetPlayerTeam())
                continue;

            Transform playerTransform = client.transform;
            float distanceToThisTarget = (transform.position - playerTransform.position).sqrMagnitude;

            if(distanceToThisTarget < closestDistance)
            {
                closestPlayer = playerTransform;
                closestDistance = distanceToThisTarget;
            }
        }


        return closestPlayer;
    }



    private NetworkPlayerCharacter FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(
        shooterClientId,
        out NetworkClient client))
            return null;
        if (client.PlayerObject == null)
            return null;
        return client.PlayerObject
        .GetComponent<NetworkPlayerCharacter>();
    }



    public void SetHoming(float homingDistance, float homingRotationSpeed)
    {
        if (!IsServer)
            return;

        isHoming = true;
        this.homingDistance = homingDistance;
        this.homingRotationSpeed = homingRotationSpeed;
    }



}
