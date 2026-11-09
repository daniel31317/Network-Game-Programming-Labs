using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UI;
using static Definitions;

public class NetworkPlayerCharacter : NetworkBehaviour
{
    [Header("PlayerName")]
    [SerializeField] protected NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player");
    [SerializeField] protected TMP_Text PlayerNameText;

    [Header("Health")]
    [SerializeField] protected NetworkVariable<int> CurrentHealth = new NetworkVariable<int>(100);
    [SerializeField] protected NetworkVariable<int> MaxHealth = new NetworkVariable<int>(100);
    [SerializeField] protected int HealthRegen = 3;
    [SerializeField] protected GameObject HealthBar;
    [SerializeField] protected Image HealthBarVisual;
    [SerializeField] protected TMP_Text HealthText;

    [Header("Gun")]
    [SerializeField] protected int CurrentAmmo = 30;
    [SerializeField] protected int MaxAmmo = 30;
    [SerializeField] protected float FireInterval = 0.2f;
    [SerializeField] protected int BulletDamage = 10;
    [SerializeField] protected NetworkObject projectilePrefab;
    [SerializeField] protected GameObject predictedProjectilePrefab;
    [SerializeField] protected GameObject muzzleFlashPrefab;
    protected Transform firePoint;
    protected float nextFireTime;

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 5f;
    protected GameObject playerVisual;
    protected Rigidbody2D rb;
    protected Vector2 moveInput;
    protected Vector2 aimInput;
    protected PlayerControls controls;
    protected Camera mainCamera;
    protected float aimAngleOffset = -90f;
    protected NetworkVariable<bool> CanMove = new NetworkVariable<bool>(true);


    [Header("Ability Cooldowns")]
    [SerializeField] protected float AbilityOneCooldown = 10.0f;
    protected NetworkVariable<float> AbilityOneOffCooldown = new NetworkVariable<float>(0.0f);
    [SerializeField] protected float AbilityTwoCooldown = 10.0f;
    protected NetworkVariable<float> AbilityTwoOffCooldown = new NetworkVariable<float>(0.0f);
    [SerializeField] protected float AbilityThreeCooldown = 10.0f;
    protected NetworkVariable<float> AbilityThreeOffCooldown = new NetworkVariable<float>(0.0f);
    [SerializeField] protected float AbilityFourCooldown = 10.0f;
    protected NetworkVariable<float> AbilityFourOffCooldown = new NetworkVariable<float>(0.0f);
    protected float abilityOneOffCooldownLocal = 0.0f;
    protected float abilityTwoOffCooldownLocal = 0.0f;
    protected float abilityThreeOffCooldownLocal = 0.0f;
    protected float abilityFourOffCooldownLocal = 0.0f;


    [Header("Ability Prefabs")]
    [SerializeField] protected GameObject AbilityOnePrefab;
    [SerializeField] protected GameObject AbilityOneVisualPrefab;
    [SerializeField] protected GameObject AbilityTwoPrefab;
    [SerializeField] protected GameObject AbilityTwoVisualPrefab;
    [SerializeField] protected GameObject AbilityThreePrefab;
    [SerializeField] protected GameObject AbilityThreeVisualPrefab;
    [SerializeField] protected GameObject AbilityFourPrefab;
    [SerializeField] protected GameObject AbilityFourVisualPrefab;

    protected AbilityUIManager abilityUiManager;


    [Header("Tracking")]
    [SerializeField] protected NetworkVariable<bool> IsAlive = new NetworkVariable<bool>(true);
    [SerializeField] bool IsTyping = false;
    [SerializeField] protected NetworkVariable<Team> PlayerTeam = new NetworkVariable<Team>(Team.SPECTATOR);


    [Header("Respawn")]
    protected NetworkVariable<float> RespawnTime = new NetworkVariable<float>(0.0f);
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

        IsAlive.OnValueChanged += OnIsAliveValueChanged;

        InitialiseCamera();

        if(IsOwner)
        {
            if (PlayerSpawnerManager.instance != null)
            {
                SetPlayerNameServerRpc(PlayerSpawnerManager.instance.GetPlayerName(OwnerClientId));
                SetPlayerTeamServerRpc(PlayerSpawnerManager.instance.GetTeam(OwnerClientId));
            }
        }

        if (IsServer)
        {
            CurrentHealth.Value = MaxHealth.Value;
        }


        UpdateHealthBarDisplay();

        SetHealthBarAndPlayerNameColour();
    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnPlayerNameValueChanged;
        PlayerTeam.OnValueChanged -= OnPlayerTeamChanged;

        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MaxHealth.OnValueChanged -= OnHealthValueChanged;

        IsAlive.OnValueChanged -= OnIsAliveValueChanged;
    }

    private void OnPlayerNameValueChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void OnHealthValueChanged(int previousValue, int newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void OnPlayerTeamChanged(Team previousTeam, Team newTeam)
    {
        SetHealthBarAndPlayerNameColour();
    }

    private void OnAmmoValueChanged(int previousValue, int newValue)
    {
        //UpdateAmmoDisplay();
    }

    private void OnIsAliveValueChanged(bool previousValue, bool newValue)
    {
        //UpdatePlayerVisual();
    }


    protected virtual void Update()
    {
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
    }

    protected virtual void FixedUpdate()
    {

        if (!IsOwner || !IsAlive.Value || IsTyping)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        HandlePlayerMovement();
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
        if(controls.Player.Ability1.WasPressedThisFrame())
        {
            RequestUseAbilityOneServerRpc();
        }
    
        if(controls.Player.Ability2.WasPressedThisFrame())
        {
            RequestUseAbilityTwoServerRpc();
        }
    
        if(controls.Player.Ability3.WasPressedThisFrame())
        {
            RequestUseAbilityThreeServerRpc();
        }
    
        if(controls.Player.Ability4.WasPressedThisFrame())
        {
            RequestUseAbilityFourServerRpc();
        }
    
    }


    protected virtual void HandleShootingInput()
    {
        if (controls.Player.Reload.WasPressedThisFrame())
        {
            RequestReloadServerRpc();
        }

        if (controls.Player.FireWeapon.IsPressed())
        {
            if (!IsServer)
            {
                if (Time.time < nextFireTime)
                    return;

                if (CurrentAmmo <= 0)
                    return;

                nextFireTime = Time.time + FireInterval;

                Instantiate(predictedProjectilePrefab, firePoint.position, firePoint.rotation);
            }
            RequestFireServerRpc(firePoint.position, firePoint.rotation);
        }
    }


    [Rpc(SendTo.Server)]
    private void RequestRespawnServerRpc()
    {
        if (!IsAlive.Value && Time.time >= RespawnTime.Value)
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
        Color white = new Color32(255, 255, 255, 255);
        Color red = new Color32(255, 30, 30, 255);

        if (IsOwner)
        {
            PlayerNameText.color = Color.white;
            HealthBarVisual.color = Color.white;
            HealthText.color = Color.black;
            return;
        }

        Team team = Team.SPECTATOR;
        
        //this should exist since this function is only called during on netowrk spawn which should be whislt playerspawnermanager
        //i still kicking about but check just in case
        if (PlayerSpawnerManager.instance != null)
        {
            team = PlayerSpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);
        }


        if (team == PlayerTeam.Value)
        {
            PlayerNameText.color = Color.white;
            HealthBarVisual.color = Color.white;
            HealthText.color = Color.black;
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

        HealthText.text = CurrentHealth.Value.ToString();

        Vector3 newHealthBarScale = new Vector3((float)CurrentHealth.Value / (float)MaxHealth.Value, 1f, 1f);

        HealthBar.transform.localScale = newHealthBarScale;
    }

    public bool TakeDamage(int damage, NetworkPlayerCharacter shooter)
    {
        if (!IsServer)
            return false;

        if (!IsAlive.Value)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            IsAlive.Value = false;

            RespawnTime.Value = (float)NetworkManager.ServerTime.Time + respawnDelay;

            UpdateLocalRespawnTimeOwnerRpc();

            UpdateCameraFollowTargetOwnerRpc(shooter.GetComponent<NetworkObject>());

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


    protected virtual NetworkObject FireWeapon(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (!IsAlive.Value || Time.time < nextFireTime || CurrentAmmo <= 0)
            return null;

        nextFireTime = Time.time + FireInterval;
        NetworkObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
        projectile.Spawn();
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, BulletDamage);
        SpawnMuzzleFlashEveryoneRpc(spawnPosition, spawnRotation);
        ShootBullet();

        return projectile;
    }


    [Rpc(SendTo.Everyone)]
    protected virtual void SpawnAbilityOneVisualEveryoneRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef = default)
    {
        GameObject visual = Instantiate(AbilityOneVisualPrefab, spawnPosition, spawnRotation);
        BriefVisual visualData = visual.GetComponent<BriefVisual>();
        visualData.SetTransformPositonPoint(transform, posOffset);
        visualData.SetTransformRotationPoint(playerVisual.transform, rotOffset);
        visualData.SetLifetime(lifetime);
    }


    [Rpc(SendTo.Everyone)]
    protected virtual void SpawnAbilityTwoVisualEveryoneRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef = default)
    {
        GameObject visual = Instantiate(AbilityTwoVisualPrefab, spawnPosition, spawnRotation);
        BriefVisual visualData = visual.GetComponent<BriefVisual>();
        visualData.SetTransformPositonPoint(transform, posOffset);
        visualData.SetTransformRotationPoint(playerVisual.transform, rotOffset);
        visualData.SetLifetime(lifetime);
    }


    [Rpc(SendTo.Everyone)]
    protected virtual void SpawnAbilityThreeVisualEveryoneRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef = default)
    {
        GameObject visual = Instantiate(AbilityThreeVisualPrefab, spawnPosition, spawnRotation);
        BriefVisual visualData = visual.GetComponent<BriefVisual>();
        visualData.SetTransformPositonPoint(transform, posOffset);
        visualData.SetTransformRotationPoint(playerVisual.transform, rotOffset);
        visualData.SetLifetime(lifetime);
    }


    [Rpc(SendTo.Everyone)]
    protected virtual void SpawnAbilityFourVisualEveryoneRpc(Vector3 spawnPosition, Vector3 posOffset, Quaternion spawnRotation, Vector3 rotOffset, float lifetime, NetworkObjectReference netObjRef = default)
    {
        GameObject visual = Instantiate(AbilityFourVisualPrefab, spawnPosition, spawnRotation);
        BriefVisual visualData = visual.GetComponent<BriefVisual>();
        visualData.SetTransformPositonPoint(transform, posOffset);
        visualData.SetTransformRotationPoint(playerVisual.transform, rotOffset);
        visualData.SetLifetime(lifetime);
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
        if (CurrentAmmo == 0)
        {
            RequestReloadServerRpc();
            return;
        }

        CurrentAmmo--;
    }

    [Rpc(SendTo.Server)]
    public void RequestReloadServerRpc()
    {
        CurrentAmmo = MaxAmmo;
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




    [Rpc(SendTo.Server)]
    private void RequestUseAbilityOneServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityOneOffCooldown.Value)
            return;

        AbilityOneOffCooldown.Value = Time.time + AbilityOneCooldown ;

        UseAbilityOne();

        UpdateLocalAbilityOneTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityTwoServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityTwoOffCooldown.Value)
            return;

        AbilityTwoOffCooldown.Value = Time.time + AbilityTwoCooldown;

        UseAbilityTwo();

        UpdateLocalAbilityTwoTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityThreeServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityThreeOffCooldown.Value)
            return;

        AbilityThreeOffCooldown.Value = Time.time + AbilityThreeCooldown;

        UseAbilityThree();

        UpdateLocalAbilityThreeTimeOwnerRpc();
    }


    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityFourServerRpc()
    {
        if (!IsAlive.Value || Time.time < AbilityFourOffCooldown.Value)
            return;

        AbilityFourOffCooldown.Value = Time.time + AbilityFourCooldown;

        UseAbilityFour();

        UpdateLocalAbilityFourTimeOwnerRpc();
    }


    public int GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }


    [Rpc(SendTo.Server)]
    public void UpdateIfPlayerCanMoveServerRpc(bool canMove)
    {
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
        StartCoroutine(StartLerpPosition(targetPosition, duration));
    }


    protected virtual IEnumerator StartLerpPosition(Vector3 targetPosition, float duration)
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


    protected virtual void OnLerpPositionComplete()
    {
        
    }



    [Rpc(SendTo.Server)]
    public void SetParentNetworkObjectServerRpc(NetworkObjectReference obj)
    {
        if (obj.TryGet(out NetworkObject targetNetworkObject))
        {
            GetComponent<NetworkObject>().TrySetParent(targetNetworkObject);
        }
    }



    [Rpc(SendTo.Server)]
    public void ClearParentNetworkObjectServerRpc()
    {
        GetComponent<NetworkObject>().TrySetParent((Transform)null);
    }


    public Vector3 GetForwardDirection()
    {
        return playerVisual.transform.up;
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
    protected void UpdateLocalAbilityOneTimeOwnerRpc()
    {
        abilityOneOffCooldownLocal = Time.time + AbilityOneCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected void UpdateLocalAbilityTwoTimeOwnerRpc()
    {
        abilityTwoOffCooldownLocal = Time.time + AbilityTwoCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected void UpdateLocalAbilityThreeTimeOwnerRpc()
    {
        abilityThreeOffCooldownLocal = Time.time + AbilityThreeCooldown;
    }

    [Rpc(SendTo.Owner)]
    protected void UpdateLocalAbilityFourTimeOwnerRpc()
    {
        abilityFourOffCooldownLocal = Time.time + AbilityFourCooldown;
    }
}
