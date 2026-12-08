using Unity.Netcode;
using UnityEngine;

public class MinaFourAbility : Ability
{

    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private GameObject clientProjectilePrefab;
    [SerializeField] private int numberOfProjectiles;
    private float nextProjectileTime;
    private float projectileDelay;
    private int initialProjectileCount;

    private int amountFired = 0;

    private void Start()
    {
        if (!IsServer)
            return;
    }


    //gets more projectiles with more three abilities applied
    public void AddAmountOfProjectiles(int extraProjectiles)
    {
        if (!IsServer)
            return;

        if(initialProjectileCount == 0)
        {
            initialProjectileCount = numberOfProjectiles;
        }

        numberOfProjectiles = initialProjectileCount + extraProjectiles;
        Debug.Log($"Initial Amount: {numberOfProjectiles}");
    }

    protected override void UseAbility()
    {
        if (!IsServer)
            return;

        projectileDelay = abilityLifetime / numberOfProjectiles;
        nextProjectileTime = Time.time + projectileDelay;
        amountFired = 0;
    }


    protected override void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        base.Update();

        if (!IsServer)
            return;

        if (!IsSpawned) 
            return;

        float serverTime = Time.time;

        if (serverTime > nextProjectileTime)
        {
            nextProjectileTime = serverTime + projectileDelay;

            float timeElapsed = abilityLifetime - ((float)abilityDespawnTime - serverTime);

            //amount of time thats passed as a percentage
            float percentageOfTimePassed = Mathf.Clamp01(timeElapsed / abilityLifetime);

            int expectedAmountFired = Mathf.FloorToInt(percentageOfTimePassed * numberOfProjectiles);

            Vector3 pos = transform.position + (transform.up * 3f) + (transform.right * Random.Range(-1f, 1f));

            //since not all projectiles will be able to be spawned due to the nextprojectile time being too close
            //we spawn any we are missing
            while (amountFired <= expectedAmountFired && amountFired <= numberOfProjectiles)
            {
                RequestSpawnProjectileServerRpc(pos, transform.rotation * Quaternion.Euler(0, 0, 180));
            }

        }

    }


    [Rpc(SendTo.Server)]
    private void RequestSpawnProjectileServerRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        SpawnProjectile(spawnPosition, spawnRotation);
    }

    //likje firing projectile gun
    private void SpawnProjectile(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        GameObject projectile = ObjectPoolingManager.InstantiatePooledObject(projectilePrefab, spawnPosition, spawnRotation, true);

        if (projectile == null)
            return;

        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(shooterClientId.Value, abilityDamage);
        projectileData.SetHoming(10, 500);
        //this ability also appply the 3 ability
        projectileData.ApplyDebuff(typeof(MinaThreeAbility));
        SpawnClientProjectileRpc(spawnPosition, spawnRotation, shooterClientId.Value);
        amountFired++;
    }


    [Rpc(SendTo.NotServer)]
    private void SpawnClientProjectileRpc(Vector3 spawnPosition, Quaternion spawnRotation, ulong shooterClientId)
    {
        GameObject projectile = ObjectPoolingManager.InstantiatePooledObject(clientProjectilePrefab, spawnPosition, spawnRotation);

        if (projectile == null)
            return;

        PredictedProjectile projectileData = projectile.GetComponent<PredictedProjectile>();
        projectileData.SetHoming(10, 500);
        projectileData.SetShooter(shooterClientId);

    }


}
