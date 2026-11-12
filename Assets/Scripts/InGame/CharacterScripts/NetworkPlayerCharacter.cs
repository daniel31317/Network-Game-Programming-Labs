using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using static Definitions;

public class NetworkPlayerCharacter : NetworkBehaviour
{
    [Header("PlayerName")]
    [SerializeField] protected NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player");
    [SerializeField] protected TMP_Text PlayerNameText;

    [Header("Health")]
    [SerializeField] protected NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(100f);
    [SerializeField] protected NetworkVariable<float> MaxHealth = new NetworkVariable<float>(100f);
    [SerializeField] protected int HealthRegen = 3;
    [SerializeField] protected GameObject HealthBar;
    [SerializeField] protected Image HealthBarVisual;
    [SerializeField] protected TMP_Text HealthText;

    [Header("Gun")]
    [SerializeField] protected NetworkVariable<int> CurrentAmmo = new NetworkVariable<int>(30);
    [SerializeField] protected int currentAmmoLocal = 30;
    [SerializeField] protected NetworkVariable<int> MaxAmmo = new NetworkVariable<int>(30);
    [SerializeField] protected float FireInterval = 0.2f;
    [SerializeField] protected int BulletDamage = 10;
    [SerializeField] protected NetworkObject projectilePrefab;
    [SerializeField] protected GameObject predictedProjectilePrefab;
    [SerializeField] protected GameObject muzzleFlashPrefab;
    protected Transform firePoint;
    protected float nextFireTimeLocal;
    protected float nextFireTimeServer;
    protected TMP_Text remainingAmmoTxt;
    protected TMP_Text maxAmmoTxt;
    protected GameObject ammoUIObject;
    protected int unconfirmedClientShots = 0;

    [Header("Reload")]
    [SerializeField] protected NetworkVariable<bool> IsReloading = new NetworkVariable<bool>(false);
    protected Image reloadCircleImage;
    [SerializeField] protected float reloadDuration = 2.0f;
    protected float reloadEndTimeServer = 0.0f;
    protected float reloadEndTimeLocal = 0.0f;




    [Header("Movement")]
    [SerializeField] protected const float moveSpeed = 5f;
    protected GameObject playerVisual;
    protected Rigidbody2D rb;
    protected Vector2 moveInput;
    protected Vector2 aimInput;
    protected PlayerControls controls;
    protected Camera mainCamera;
    protected float aimAngleOffset = -90f;
    protected NetworkVariable<bool> CanMove = new NetworkVariable<bool>(true);
    protected NetworkVariable<bool> IsZiplining = new NetworkVariable<bool>(false);
    [SerializeField] protected const float ziplineMoveSpeed = 7.5f;
    [SerializeField] protected float ziplineDirection = 1.0f;


    [Header("Ability Cooldowns")]
    [SerializeField] protected float AbilityOneCooldown = 10.0f;
    protected float AbilityOneOffCooldownServer = 0.0f;
    [SerializeField] protected float AbilityTwoCooldown = 10.0f;
    protected float AbilityTwoOffCooldownServer = 0.0f;
    [SerializeField] protected float AbilityThreeCooldown = 10.0f;
    protected float AbilityThreeOffCooldownServer = 0.0f;
    [SerializeField] protected float AbilityFourCooldown = 10.0f;
    protected float AbilityFourOffCooldownServer = 0.0f;

    protected float abilityOneOffCooldownLocal = 0.0f;
    protected float abilityTwoOffCooldownLocal = 0.0f;
    protected float abilityThreeOffCooldownLocal = 0.0f;
    protected float abilityFourOffCooldownLocal = 0.0f;


    [Header("Ability Prefabs")]
    [SerializeField] protected GameObject AbilityOnePrefab;
    [SerializeField] protected GameObject AbilityTwoPrefab;
    [SerializeField] protected GameObject AbilityThreePrefab;
    [SerializeField] protected GameObject AbilityFourPrefab;

    protected AbilityUIManager abilityUiManager;


    [Header("Tracking")]
    [SerializeField] protected NetworkVariable<bool> IsAlive = new NetworkVariable<bool>(true);
    [SerializeField] bool IsTyping = false;
    [SerializeField] protected NetworkVariable<Team> PlayerTeam = new NetworkVariable<Team>(Team.SPECTATOR);


    [Header("Respawn")]
    protected float respawnTimeServer = 0.0f;
    protected float respawnTimeLocal = 0.0f;
    [SerializeField] private const float respawnDelay = 3f;
    public Vector3 RespawnLocation;


    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        PlayerProperties playerProps = GetComponent<PlayerProperties>();
        firePoint = playerProps.firePoint;
        playerVisual = playerProps.playerVisual;
        abilityUiManager = FindFirstObjectByType<AbilityUIManager>();
        controls = new PlayerControls();


        AmmoProperties ap = FindFirstObjectByType<AmmoProperties>();

        remainingAmmoTxt = ap.remainingAmmoTxt;
        maxAmmoTxt = ap.maxAmmoTxt;
        ammoUIObject = ap.gameObject;
        reloadCircleImage = ap.reloadImage;

    }

    private void OnEnable()
    {
        controls.Player.Enable();
    }


    private void OnDisable()
    {
        controls.Player.Disable();
    }

    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnPlayerNameValueChanged;
        PlayerTeam.OnValueChanged += OnPlayerTeamChanged;

        CurrentHealth.OnValueChanged += OnHealthValueChanged;
        MaxHealth.OnValueChanged += OnHealthValueChanged;

        CurrentAmmo.OnValueChanged += OnAmmoValueChanged;

        IsAlive.OnValueChanged += OnIsAliveValueChanged;

        InitialiseCamera();

        if(IsOwner)
        {
            if (SpawnerManager.instance != null)
            {
                SetPlayerNameServerRpc(SpawnerManager.instance.GetPlayerName(OwnerClientId));
                SetPlayerTeamServerRpc(SpawnerManager.instance.GetTeam(OwnerClientId));
            }

            maxAmmoTxt.text = MaxAmmo.Value.ToString();
            remainingAmmoTxt.text = CurrentAmmo.Value.ToString();
        }

        if (IsServer)
        {
            CurrentHealth.Value = MaxHealth.Value;
        }

        currentAmmoLocal = CurrentAmmo.Value;

        UpdateHealthBarDisplay();

        SetHealthBarAndPlayerNameColour();
    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnPlayerNameValueChanged;
        PlayerTeam.OnValueChanged -= OnPlayerTeamChanged;

        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MaxHealth.OnValueChanged -= OnHealthValueChanged;

        CurrentAmmo.OnValueChanged -= OnAmmoValueChanged;

        IsAlive.OnValueChanged -= OnIsAliveValueChanged;
    }

    private void OnPlayerNameValueChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void OnHealthValueChanged(float previousValue, float newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void OnPlayerTeamChanged(Team previousTeam, Team newTeam)
    {
        SetHealthBarAndPlayerNameColour();
    }

    private void OnAmmoValueChanged(int previousValue, int newValue)
    {

        //track unconfirmed client shots that have been requested and when they ahve been confirmed by an ammo server change then remove one here
        //this stops the client ui being jittery due to constant sync issues with the local and server ammos
        if(newValue < previousValue && unconfirmedClientShots > 0)
        {
            unconfirmedClientShots--;
        }
        else if(newValue > previousValue)
        {
            unconfirmedClientShots = 0;
        }
        currentAmmoLocal = Mathf.Max(0, newValue - unconfirmedClientShots);
        UpdateAmmoUI();
    }

    private void OnIsAliveValueChanged(bool previousValue, bool newValue)
    {
        //UpdatePlayerVisual();
    }


    protected virtual void Update()
    {
        //reload server only saves checking rpc
        if (IsServer )
        {
            ServerUpdate();
        }



        if (!IsOwner)
        {
            return;
        }



        moveInput = controls.Player.Move.ReadValue<Vector2>();
        aimInput = controls.Player.Aim.ReadValue<Vector2>();

        if (!IsAlive.Value || IsTyping)
        {
            moveInput = Vector2.zero;
            aimInput = Vector2.zero;
        }


        if(!IsAlive.Value && Time.time >= respawnTimeLocal)
        {
            RequestRespawnServerRpc();
        }


        HandleAbilityInputs();

        UpdateAbilityUI();

        HandleAimingInput();

        HandleShootingInput();

        HandleZiplineInput();
    }

    protected virtual void FixedUpdate()
    {
        if(IsServer)
        {
            ServerFixedUpdate();
        }

        if (!IsOwner || !IsAlive.Value || IsTyping)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        HandlePlayerMovement();
    }


    protected virtual void ServerUpdate()
    {
        if (!IsServer)
            return;

        if(IsReloading.Value && Time.time >= reloadEndTimeServer)
        {
            CurrentAmmo.Value = MaxAmmo.Value;
            IsReloading.Value = false;
        }
    }
    protected virtual void ServerFixedUpdate()
    {
        if (!IsServer)
            return;
    }




    protected virtual void HandlePlayerMovement()
    {
        if (!CanMove.Value)
            return;

        float speed = moveSpeed;

        if (controls.Player.Sprint.IsPressed())
        {
            speed *= 2;
        }

        rb.linearVelocity = moveInput * speed;
    }

    private void HandleAimingInput()
    {

        float distanceFromCamera = Mathf.Abs(Camera.main.transform.position.z - transform.position.z);

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(aimInput.x, aimInput.y, distanceFromCamera));

        Vector2 direction = (Vector2)mouseWorld - (Vector2)transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + aimAngleOffset;

        playerVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void HandleAbilityInputs()
    {
        if(controls.Player.Ability1.WasPressedThisFrame() && Time.time >= abilityOneOffCooldownLocal)
        {
            RequestUseAbilityOneServerRpc();
        }
    
        if(controls.Player.Ability2.WasPressedThisFrame() && Time.time >= abilityTwoOffCooldownLocal)
        {
            RequestUseAbilityTwoServerRpc();
        }
    
        if(controls.Player.Ability3.WasPressedThisFrame() && Time.time >= abilityThreeOffCooldownLocal)
        {
            RequestUseAbilityThreeServerRpc();
        }
    
        if(controls.Player.Ability4.WasPressedThisFrame() && Time.time >= abilityFourOffCooldownLocal)
        {
            RequestUseAbilityFourServerRpc();
        }
    
    }


    protected virtual void HandleShootingInput()
    {
        if (IsReloading.Value)
        {
            UpdateReloadUI();
            return;
        }


        if (controls.Player.Reload.WasPressedThisFrame() && currentAmmoLocal != MaxAmmo.Value)
        {
            reloadEndTimeLocal = Time.time + reloadDuration;

            RequestStartReloadServerRpc();

            return;
        }

        if (controls.Player.FireWeapon.IsPressed())
        {

            if (Time.time < nextFireTimeLocal)
                return;

            if (currentAmmoLocal <= 0)
            {
                RequestStartReloadServerRpc();
                return;
            }

            nextFireTimeLocal = Time.time + FireInterval;

            if (!IsServer)
            {
                unconfirmedClientShots++;
                currentAmmoLocal--;
                UpdateAmmoUI();
                Instantiate(predictedProjectilePrefab, firePoint.position, firePoint.rotation);
            }
            RequestFireServerRpc(firePoint.position, firePoint.rotation);
        }
    }


    private void HandleZiplineInput()
    {
        if (controls.Player.Zipline.WasPressedThisFrame())
        {
            if (!CanZipline())
                return;

            if (!IsZiplining.Value)
            {
                SetZipliningStateServerRpc(true);
                UpdateRigidbodyAndInterpolateEveryoneRpc(true);

                Vector3 zipPos = new Vector3(0, transform.position.y, transform.position.z - 2);
                StartCoroutine(StartZiplineLerpPosition(zipPos, 0.3f));

                Vector2 forwardDir = GetForwardDirection();
                if(forwardDir.y >= 0)
                {
                    ziplineDirection = 1.0f;
                }
                else
                {
                    ziplineDirection = -1.0f;
                }

            }
            else
            {
                GetOffZipline();
            }
            
        }


        if(IsZiplining.Value)
        {
            if(PlayerTeam.Value == Team.BLUE)
            {
                if(transform.position.y >= ZiplineManager.instance.GetYCutOffValueForBlueZipline())
                {
                    GetOffZipline();
                }
            }
            else if(PlayerTeam.Value == Team.RED)
            {
                if (transform.position.y <= ZiplineManager.instance.GetYCutOffValueForRedZipline())
                {
                    GetOffZipline();
                }
            }


            moveInput = new Vector2(0, ziplineDirection);

            rb.linearVelocity = moveInput * ziplineMoveSpeed;
        }



    }


    private bool CanZipline()
    {
        if (Mathf.Abs(transform.position.x) > 3.0f)
        {
            return false;
        }

        if (PlayerTeam.Value == Team.BLUE)
        {
            if (transform.position.y >= ZiplineManager.instance.GetYCutOffValueForBlueZipline())
            {
                return false;
            }
        }

        if (PlayerTeam.Value == Team.RED)
        {
            if (transform.position.y <= ZiplineManager.instance.GetYCutOffValueForRedZipline())
            {
                return false;
            }
        }

        return true;
    }


    private void GetOffZipline()
    {
        Vector3 offPos = new Vector3(0, transform.position.y, transform.position.z + 2);
        StartCoroutine(StartZiplineLerpPosition(offPos, 0.1f));

        SetZipliningStateServerRpc(false);
        UpdateRigidbodyAndInterpolateEveryoneRpc(false);
    }






    [Rpc(SendTo.Server)]
    private void RequestRespawnServerRpc()
    {
        if (!IsAlive.Value && Time.time >= respawnTimeServer)
        {
            RespawnServerRpc();
        }
    }


    [Rpc(SendTo.Server)]
    private void SetPlayerNameServerRpc(FixedString64Bytes newName)
    {
        PlayerName.Value = newName;
    }

    [Rpc(SendTo.Server)]
    public void SetPlayerTeamServerRpc(Team newTeam)
    {
        PlayerTeam.Value = newTeam;
    }

    private void SetHealthBarAndPlayerNameColour()
    {
        Color red = new Color32(255, 30, 30, 255);

        if (IsOwner)
        {
            PlayerNameText.color = Color.white;
            HealthBarVisual.color = Color.white;
            HealthText.color = red;
            return;
        }

        Team team = Team.SPECTATOR;
        
        //this should exist since this function is only called during on netowrk spawn which should be whislt playerspawnermanager
        //i still kicking about but check just in case
        if (SpawnerManager.instance != null)
        {
            team = SpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);
        }


        if (team == PlayerTeam.Value)
        {
            PlayerNameText.color = Color.white;
            HealthBarVisual.color = Color.white;
            HealthText.color = red;
        }
        else
        {
            PlayerNameText.color = red;
            HealthBarVisual.color = red;
            HealthText.color = Color.white;
        }
    }



    private void UpdateHealthBarDisplay()
    {
        PlayerNameText.text = PlayerName.Value.ToString();

        int health = Mathf.CeilToInt(CurrentHealth.Value);

        HealthText.text = health.ToString();

        Vector3 newHealthBarScale = new Vector3(CurrentHealth.Value / MaxHealth.Value, 1f, 1f);

        HealthBar.transform.localScale = newHealthBarScale;
    }

    public bool TakeDamage(float damage, NetworkPlayerCharacter shooter)
    {
        if (!IsServer)
            return false;

        if (!IsAlive.Value)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            IsAlive.Value = false;

            respawnTimeServer = Time.time + (respawnDelay * 0.95f);

            UpdateLocalRespawnTimeOwnerRpc();

            UpdateCameraFollowTargetOwnerRpc(shooter.GetComponent<NetworkObject>());

            return true;
        }
        return false;
    }



    public bool TakeDamage(float damage, NetworkObject shooter)
    {
        if (!IsServer)
            return false;

        if (!IsAlive.Value)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            IsAlive.Value = false;

            respawnTimeServer = Time.time + (respawnDelay * 0.95f);

            UpdateLocalRespawnTimeOwnerRpc();

            UpdateCameraFollowTargetOwnerRpc(shooter);

            return true;
        }
        return false;
    }







    [Rpc(SendTo.Owner)]
    private void UpdateLocalRespawnTimeOwnerRpc()
    {
        respawnTimeLocal = Time.time + respawnDelay;
    }



    [Rpc(SendTo.Server)]
    protected void RequestFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        FireWeapon(spawnPosition, spawnRotation);
    }

    [Rpc(SendTo.Server)]
    protected void RequestBurstFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, float burstInterval)
    {
        FireWeaponBurst(spawnPosition, spawnRotation, burstInterval);
    }


    protected virtual NetworkObject FireWeapon(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (!IsAlive.Value || Time.time < nextFireTimeServer || CurrentAmmo.Value <= 0)
            return null;

        //allow for a little bit of network buffer
        nextFireTimeServer = Time.time + (FireInterval * 0.95f);
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, BulletDamage);
        SpawnMuzzleFlashEveryoneRpc(spawnPosition, spawnRotation);
        ShootBullet();

        return projectile;
    }

    protected virtual NetworkObject FireWeaponBurst(Vector3 spawnPosition, Quaternion spawnRotation, float burstInterval)
    {
        if (!IsAlive.Value || Time.time < nextFireTimeServer || CurrentAmmo.Value <= 0)
            return null;

        nextFireTimeServer = Time.time + (burstInterval * 0.95f);
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, BulletDamage);
        SpawnMuzzleFlashEveryoneRpc(spawnPosition, spawnRotation);
        ShootBullet();

        return projectile;
    }


    [Rpc(SendTo.Everyone)]
    private void SpawnMuzzleFlashEveryoneRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        GameObject muzzleFlash = Instantiate(muzzleFlashPrefab, spawnPosition, spawnRotation);
        BriefVisual muzzleFlashData = muzzleFlash.GetComponent<BriefVisual>();
        muzzleFlashData.SetTransformPositonPoint(firePoint);
    }

    public void ShootBullet()
    {
        if (!IsServer)
            return;

        if (CurrentAmmo.Value == 0)
        {
            RequestStartReloadServerRpc();
            return;
        }

        CurrentAmmo.Value--;
    }

    [Rpc(SendTo.Server)]
    public void RequestStartReloadServerRpc()
    {
        reloadEndTimeServer = Time.time + (reloadDuration * 0.95f);
        IsReloading.Value = true;
    }


    [Rpc(SendTo.Server)]
    private void RespawnServerRpc()
    {
        TeleportPlayerOwnerRpc(RespawnLocation);
        CurrentHealth.Value = MaxHealth.Value;
        IsAlive.Value = true;
        UpdateCameraFollowTargetOwnerRpc(GetComponent<NetworkObject>());
    }



    [Rpc(SendTo.Owner)]
    private void UpdateCameraFollowTargetOwnerRpc(NetworkObjectReference followNetworkObjectRef)
    {
        CameraFollow cam = Camera.main.gameObject.GetComponent<CameraFollow>();

        if (cam != null)
        {
            if (followNetworkObjectRef.TryGet(out NetworkObject netObject))
            {
                cam.SetTarget(netObject.transform);
            }
        }
    }


    [Rpc(SendTo.Owner)]
    private void TeleportPlayerOwnerRpc(Vector3 position)
    {
        transform.position = position;
    }


    [Rpc(SendTo.Server)]
    public void RequestTeleportPlayerServerRpc(Vector3 position)
    {
        TeleportPlayerOwnerRpc(position);
    }



    protected void UpdateAmmoUI()
    {
        remainingAmmoTxt.text = currentAmmoLocal.ToString();
    }


    public void UpdateTypingStatus(bool isTyping)
    {
        IsTyping = isTyping;
    }



    public FixedString64Bytes GetPlayerName()
    {
        return PlayerName.Value;
    }

    public Team GetPlayerTeam()
    {
        return PlayerTeam.Value;
    }


    private void InitialiseCamera()
    {
        if (!IsOwner)
        {
            return;
        }

        mainCamera = Camera.main;

        if (mainCamera)
        {
            CameraFollow cameraFollow = mainCamera.GetComponent<CameraFollow>();
            if (cameraFollow)
            {
                cameraFollow.SetTarget(transform);
            }

        }
    }


    private void UpdateAbilityUI()
    {
        abilityUiManager.abilityOne.fillAmount = 1 - Mathf.Clamp01((abilityOneOffCooldownLocal - Time.time) / AbilityOneCooldown);
        abilityUiManager.abilityTwo.fillAmount = 1 - Mathf.Clamp01((abilityTwoOffCooldownLocal - Time.time) / AbilityTwoCooldown);
        abilityUiManager.abilityThree.fillAmount = 1 - Mathf.Clamp01((abilityThreeOffCooldownLocal - Time.time) / AbilityThreeCooldown);
        abilityUiManager.abilityFour.fillAmount = 1 - Mathf.Clamp01((abilityFourOffCooldownLocal - Time.time) / AbilityFourCooldown);
    }

    private void UpdateReloadUI()
    {
        reloadCircleImage.fillAmount = 1 - Mathf.Clamp01((reloadEndTimeLocal - Time.time) / reloadDuration);
    }




    [Rpc(SendTo.Server)]
    private void RequestUseAbilityOneServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityOneOffCooldownServer)
            return;

        AbilityOneOffCooldownServer = Time.time + (AbilityOneCooldown * 0.95f);

        UseAbilityOne();

        UpdateLocalAbilityOneTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityTwoServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityTwoOffCooldownServer)
            return;

        AbilityTwoOffCooldownServer = Time.time + (AbilityTwoCooldown * 0.95f);

        UseAbilityTwo();

        UpdateLocalAbilityTwoTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityThreeServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityThreeOffCooldownServer)
            return;

        AbilityThreeOffCooldownServer = Time.time + (AbilityThreeCooldown * 0.95f);

        UseAbilityThree();

        UpdateLocalAbilityThreeTimeOwnerRpc();
    }


    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityFourServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityFourOffCooldownServer)
            return;

        AbilityFourOffCooldownServer = Time.time + (AbilityFourCooldown * 0.95f);

        UseAbilityFour();

        UpdateLocalAbilityFourTimeOwnerRpc();
    }


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }


    [Rpc(SendTo.Server)]
    public void UpdateIfPlayerCanMoveServerRpc(bool canMove)
    {
        CanMove.Value = canMove;
    }

    public void UpdateIfPlayerCanMove(bool canMove)
    {
        if (!IsServer)
            return;

        CanMove.Value = canMove;
    }



    [Rpc(SendTo.Everyone)]
    public void UpdateRigidbodyAndInterpolateEveryoneRpc(bool usesKinematic)
    {
        if (usesKinematic)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = Vector2.zero;
        }

    }


    public void SetParentNetworkObject(NetworkObjectReference obj)
    {
        if (!IsServer)
            return;


        if (obj.TryGet(out NetworkObject targetNetworkObject))
        {
            GetComponent<NetworkObject>().TrySetParent(targetNetworkObject);
        }
    }



    public void ClearParentNetworkObject()
    {
        if (!IsServer)
            return;

        GetComponent<NetworkObject>().TrySetParent((Transform)null);
    }



    [Rpc(SendTo.Owner)]
    public void SetLocalPLayerPositionOwnerRpc(Vector3 localPosition)
    {
        if (transform.parent == null)
            return;

        transform.localPosition = localPosition;
    }

    [Rpc(SendTo.Owner)]
    protected void StartLerpPositionCoroutineOwnerRpc(Vector3 targetPosition, float duration)
    {
        StartCoroutine(StartAbilityLerpPosition(targetPosition, duration));
    }


    [Rpc(SendTo.Server)]
    protected void SetZipliningStateServerRpc(bool onZipline)
    {
        IsZiplining.Value = onZipline;
        CanMove.Value = !onZipline;
    }


    protected virtual IEnumerator StartAbilityLerpPosition(Vector3 targetPosition, float duration)
    {
        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.position = targetPosition;

        UpdateIfPlayerCanMoveServerRpc(true);

        OnLerpPositionComplete();
    }

    protected virtual IEnumerator StartZiplineLerpPosition(Vector3 targetPosition, float duration)
    {
        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.position = targetPosition;
    }


    protected virtual void OnLerpPositionComplete()
    {
        
    }


    public Vector3 GetForwardDirection()
    {
        return playerVisual.transform.up;
    }
    public Transform GetPlayerVisualTransform()
    {
        return playerVisual.transform;
    }

    public bool GetIsAlive()
    {
        return IsAlive.Value;
    }

    protected virtual void UseAbilityOne()
    {

    }
    protected virtual void UseAbilityTwo()
    {

    }

    protected virtual void UseAbilityThree()
    {

    }
    protected virtual void UseAbilityFour()
    {

    }

    [Rpc(SendTo.Owner)]
    protected virtual void UpdateLocalAbilityOneTimeOwnerRpc()
    {
        abilityOneOffCooldownLocal = Time.time + AbilityOneCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected virtual void UpdateLocalAbilityTwoTimeOwnerRpc()
    {
        abilityTwoOffCooldownLocal = Time.time + AbilityTwoCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected virtual void UpdateLocalAbilityThreeTimeOwnerRpc()
    {
        abilityThreeOffCooldownLocal = Time.time + AbilityThreeCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected virtual void UpdateLocalAbilityFourTimeOwnerRpc()
    {
        abilityFourOffCooldownLocal = Time.time + AbilityFourCooldown;
    }
}
