using Unity.Netcode;
using UnityEngine;

public class MinaFourAbility : Ability
{

    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private int numberOfProjectiles;
    private float nextProjectileTime;
    private float projectileDelay;

    private int count = 0;

    protected override void UseAbility()
    {
        projectileDelay = abilityLifetime / numberOfProjectiles;
        nextProjectileTime = Time.time + projectileDelay;
    }


    protected override void Update()
    {
        base.Update();

        if (!IsServer)
            return;

        if (Time.time > nextProjectileTime)
        {
            nextProjectileTime = Time.time + projectileDelay;

            Vector3 pos = transform.position + (transform.up * 3f) + (transform.right * Random.Range(-1f, 1f));

            RequestSpawnProjectileRpc(pos, transform.rotation * Quaternion.Euler(0, 0, 180));

            count++;
            Debug.Log($"Count {count}");
        }

    }


    [Rpc(SendTo.Server)]
    private void RequestSpawnProjectileRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        SpawnProjectile(spawnPosition, spawnRotation);
    }


    private void SpawnProjectile(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, abilityDamage);
        projectileData.SetHoming(10, 500);

    }


}
