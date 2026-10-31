using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private GameObject predictedProjectilePrefab;
    [SerializeField] private GameObject muzzleFlashPrefab;
    [SerializeField] private Transform firePoint;

    private PlayerNetworkData networkData;


    [SerializeField] private TMP_Text ammoInfoText;

    public NetworkVariable<int> Ammo =
    new NetworkVariable<int>(30);

    public NetworkVariable<int> MaxAmmo =
    new NetworkVariable<int>(30);

    public NetworkVariable<float> fireInterval =
    new NetworkVariable<float>(0.0f);

    public NetworkVariable<int> bulletDamage =
    new NetworkVariable<int>(10);

    private PlayerControls controls;
    private float nextFireTime;

    [Serializable]
    public enum WeaponType
    {
        PISTOL,
        SHOTGUN,
        SMG,
        RIFLE,
        NUM_WEAPONS
    }


    [SerializeField] private WeaponType weaponType;   


    private void Awake()
    {
        controls = new PlayerControls();
        networkData = GetComponent<PlayerNetworkData>();
    }
    public override void OnNetworkSpawn()
    {
        Ammo.OnValueChanged += OnAmmoChange;
        MaxAmmo.OnValueChanged += OnAmmoChange;

        SwitchWeaponRpc(weaponType);

        OnAmmoChange(0, Ammo.Value);

        if (IsOwner)
            controls.Player.Enable();
    }

    public override void OnNetworkDespawn()
    {
        Ammo.OnValueChanged -= OnAmmoChange;
        MaxAmmo.OnValueChanged -= OnAmmoChange;


        if (IsOwner)
            controls.Player.Disable();
    }
    private void Update()
    {
        if (!IsOwner)
            return;

        if(!networkData.IsAlive.Value)
            return;

        if (networkData.IsTyping.Value)
            return;

        if (controls.Player.Reload.WasPressedThisFrame())
        {
            RequestReloadRpc();
        }

       
        if (controls.Player.FireWeapon.IsPressed())
        {
            if(!IsServer)
            {
                if (Time.time < nextFireTime)
                    return;

                if (Ammo.Value <= 0)
                    return;

                nextFireTime = Time.time + fireInterval.Value;

                Instantiate(predictedProjectilePrefab, firePoint.position, firePoint.rotation);
            }
            RequestFireRpc(firePoint.position, firePoint.rotation);
        }



        if (controls.Player.SwitchWeapon.WasPressedThisFrame())
        {
            
            int newGunIndex = (int)weaponType + 1;

            if (newGunIndex == (int)WeaponType.NUM_WEAPONS)
            {
                newGunIndex = 0;
            }
            weaponType = (WeaponType)newGunIndex;
            SwitchWeaponRpc(weaponType);
        }
    }

    public void OnAmmoChange(int previousAmount, int newAmount)
    {
        ammoInfoText.text = $"Ammo: \n {Ammo.Value}/{MaxAmmo.Value}";
    }



    [Rpc(SendTo.Server)]
    private void RequestFireRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {

        if (!networkData.IsAlive.Value)
            return;

        if (Time.time < nextFireTime)
            return;

        if (Ammo.Value <= 0)
            return;

        nextFireTime = Time.time + fireInterval.Value;
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation); 
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, bulletDamage.Value);

        SpawnMuzzleFlashClientRpc(spawnPosition, spawnRotation);

        ShootBullet();
    }








    [Rpc(SendTo.Owner)]
    private void SpawnMuzzleFlashClientRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        GameObject muzzleFlash = Instantiate(muzzleFlashPrefab, spawnPosition, spawnRotation);
        MuzzleFlash muzzleFlashData = muzzleFlash.GetComponent<MuzzleFlash>();
        muzzleFlashData.SetFirePoint(firePoint);
    }


    public void ShootBullet()
    {
        if (!IsServer)
            return;
        if (Ammo.Value == 0)
        {
            return;
        }

        Ammo.Value--;
    }



    [Rpc(SendTo.Server)]
    public void RequestReloadRpc()
    {
        if (!IsServer)
            return;

        Ammo.Value = MaxAmmo.Value;
    }

    [Rpc(SendTo.Server)]
    public void SwitchWeaponRpc(WeaponType type)
    {
        if(!IsServer) return;
        switch (type)
        {
            case WeaponType.PISTOL:
                bulletDamage.Value = 10;
                fireInterval.Value = 0.3f;
                MaxAmmo.Value = 13;
                Ammo.Value = MaxAmmo.Value;
                break;
            case WeaponType.SHOTGUN:
                bulletDamage.Value = 10;
                fireInterval.Value = 1.0f;
                MaxAmmo.Value = 5;
                Ammo.Value = MaxAmmo.Value;
                break;
            case WeaponType.SMG:
                bulletDamage.Value = 10;
                fireInterval.Value = 0.1f;
                MaxAmmo.Value = 20;
                Ammo.Value = MaxAmmo.Value;
                break;
            case WeaponType.RIFLE:
                bulletDamage.Value = 10;
                fireInterval.Value = 0.4f;
                MaxAmmo.Value = 30;
                Ammo.Value = MaxAmmo.Value;            
                break;
        }
        OnAmmoChange(0, 0);
    }
}


