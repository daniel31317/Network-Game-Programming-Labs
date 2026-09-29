using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;
public class PlayerWeapon : NetworkBehaviour
{
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private NetworkObject muzzleFlashPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float fireInterval = 0.1f;
    [SerializeField] private float bulletDamage = 10.0f;

    [SerializeField] private TMP_Text ammoInfoText;

    public NetworkVariable<int> Ammo =
    new NetworkVariable<int>(30);

    public NetworkVariable<int> MaxAmmo =
    new NetworkVariable<int>(30);
    private PlayerControls controls;
    private float nextFireTime;

    [Serializable]
    public enum WeaponType
    {
        SMG,
        SNIPER
    }


    [SerializeField] private WeaponType weaponType;   


    private void Awake()
    {
        controls = new PlayerControls();

        switch(weaponType)
        {
            case WeaponType.SMG:
                bulletDamage = 10.0f;
                fireInterval = 0.1f;
                Ammo.Value = 30;
                MaxAmmo.Value = 30;
                break;
            case WeaponType.SNIPER:
                bulletDamage = 50.0f;
                fireInterval = 1.0f;
                Ammo.Value = 5;
                MaxAmmo.Value = 5;
                break;
        }
    }
    public override void OnNetworkSpawn()
    {
        Ammo.OnValueChanged += OnAmmoChange;
        MaxAmmo.OnValueChanged += OnAmmoChange;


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

        if (controls.Player.Reload.IsPressed())
        {
            RequestReloadRpc();
        }

       
        if (controls.Player.FireWeapon.IsPressed())
        {
            RequestFireRpc(firePoint.position, firePoint.rotation);
        }
    }

    public void OnAmmoChange(int previousAmount, int newAmount)
    {
        ammoInfoText.text = $"{Ammo.Value}/{MaxAmmo.Value}";
    }



    [Rpc(SendTo.Server)]
    private void RequestFireRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (Time.time < nextFireTime)
            return;

        if (Ammo.Value <= 0)
            return;

        nextFireTime = Time.time + fireInterval;
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation); 
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId);

        NetworkObject muzzleFlash = Instantiate(muzzleFlashPrefab, spawnPosition, spawnRotation);
        muzzleFlash.Spawn();
        NetworkMuzzleFlash muzzleFlashData = muzzleFlash.GetComponent<NetworkMuzzleFlash>();
        muzzleFlashData.SetFirePoint(firePoint);

        ShootBullet();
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
}


