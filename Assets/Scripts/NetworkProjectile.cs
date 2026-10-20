using System;
using Unity.Netcode;
using UnityEngine;

public class NetworkProjectile : NetworkBehaviour
{

    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;
    private int damage = 10;

    private ulong shooterClientId;
    private float despawnTime;
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        despawnTime = Time.time + lifetime;
    }
    private void Update()
    {
        if (!IsServer)
            return;
        transform.position += transform.up * speed * Time.deltaTime; 
        if (Time.time >= despawnTime) 
        { 
            NetworkObject.Despawn(); 
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsServer)
            return;
        PlayerNetworkData target =
        other.GetComponent<PlayerNetworkData>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                PlayerNetworkData shooter = FindShooter();

                if (target.TakeDamage(damage, shooter))
                {
                    if (shooter != null)
                        shooter.AddScore(1);
                }
            }
        }

        NetworkEnemy enemy = other.GetComponent<NetworkEnemy>();
        if (enemy != null)
        {
            bool killedEnemy = enemy.TakeDamage(10);
            if (killedEnemy)
            {
                PlayerNetworkData shooter = FindShooter();
                if (shooter != null)
                    shooter.AddScore(1);
            }
        }

        NetworkObject.Despawn();
    }

    private PlayerNetworkData FindShooter()
    {
        if (!NetworkManager.ConnectedClients.TryGetValue(
        shooterClientId,
        out NetworkClient client))
            return null;
        if (client.PlayerObject == null)
            return null;
        return client.PlayerObject
        .GetComponent<PlayerNetworkData>();
    }


    public void Initialise(ulong clientId, int bulletDamage)
    {
        if (!IsServer)
            return;
        shooterClientId = clientId;
        damage = bulletDamage;
    }

}
