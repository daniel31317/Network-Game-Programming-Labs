using Unity.Netcode;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class MinaFourAbility : Ability
{

    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private int numberOfProjectiles;
    private float nextProjectileTime;
    private float projectileDelay;

    private int amountFired = 0;


    //gets more projectiles with more three abilities applied
    public void AddAmountOfProjectiles(int extraProjectiles)
    {
        numberOfProjectiles += extraProjectiles;
        Debug.Log($"Initial Amount: {numberOfProjectiles}");
    }

    protected override void UseAbility()
    {
        projectileDelay = abilityLifetime / numberOfProjectiles;
        nextProjectileTime = (float)NetworkManager.Singleton.ServerTime.Time + projectileDelay;
    }


    protected override void Update()
    {
        base.Update();

        if (!IsServer)
            return;

        if (!IsSpawned) 
            return;

        float serverTime = (float)NetworkManager.Singleton.ServerTime.Time;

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

            Debug.Log($"Count: {amountFired}");

        }

    }


    [Rpc(SendTo.Server)]
    private void RequestSpawnProjectileServerRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        SpawnProjectile(spawnPosition, spawnRotation);
    }


    private void SpawnProjectile(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(shooterClientId.Value, abilityDamage);
        projectileData.SetHoming(10, 500);
        //this ability also appply the 3 ability
        projectileData.ApplyDebuff(typeof(MinaThreeAbility));
        amountFired++;
    }


}
