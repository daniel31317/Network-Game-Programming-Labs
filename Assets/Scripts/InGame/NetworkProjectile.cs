using System;
using System.Diagnostics;
using Unity.Netcode;
using UnityEngine;

public class NetworkProjectile : NetworkBehaviour
{

    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;
    private int damage = 10;

    private ulong shooterClientId;
    private float despawnTime;

    private Type debuffType = null;

    private Rigidbody2D rb;
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        despawnTime = Time.time + lifetime;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }


    private void Update()
    {
        if (!IsServer)
            return;

        if (Time.time >= despawnTime) 
        { 
            NetworkObject.Despawn(); 
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        rb.MovePosition(rb.position + (Vector2)transform.up * speed * Time.fixedDeltaTime );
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
        NetworkPlayerCharacter target =
        other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                NetworkPlayerCharacter shooter = FindShooter();

                //target is killed
                if (target.TakeDamage(damage, shooter))
                {
                    
                    if (shooter != null)
                    {
                        //shooter.AddScore(1);
                    }
                }


                ApplyDebuffOnHit(other);
            }
        }

        NetworkEnemy enemy = other.GetComponent<NetworkEnemy>();
        if (enemy != null)
        {
            bool killedEnemy = true;// enemy.TakeDamage(10);
            if (killedEnemy)
            {
                NetworkPlayerCharacter shooter = FindShooter();
                if (shooter != null)
                {
                    //shooter.AddScore(1);
                }
            }
        }

        NetworkObject.Despawn();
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


    public void Initialise(ulong clientId, int bulletDamage)
    {
        if (!IsServer)
            return;
        shooterClientId = clientId;
        damage = bulletDamage;
    }

}
