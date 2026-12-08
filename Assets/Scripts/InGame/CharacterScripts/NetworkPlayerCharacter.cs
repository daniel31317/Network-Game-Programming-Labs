using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using static Definitions;

public class NetworkPlayerCharacter : NetworkBehaviour
{

    //https://giannisakritidis.com/blog/Enum-Flags-In-Unity/
    //using bitmasking to store multiple booleans within one byte
    [System.Flags]
    public enum PlayerStateFlags : byte
    {
        IsAlive = 1, //0000 0001
        CanMove = 1 << 1, //0000 0010
        IsZiplining = 1 << 2, //0000 0100
        IsReloading = 1 << 3, //0000 1000
        IsDisconnected = 1 << 4, //0001 0000
        IsStunned = 1 << 5, //0010 0000
        ReturnToLobby = 1 << 6 //0100 0000
    }

    protected NetworkVariable<PlayerStateFlags> PlayerStates = new NetworkVariable<PlayerStateFlags>();


    //moved these functions up here so they with similar stuff
    public bool IsPlayerStateActive(PlayerStateFlags flag)
    {
        //check if both the playerstate is 1 and the flag (which is always 1)
        //if both are 1 the flag that state must be active (true)
        //example player is alive (0000 0001) and the flag is the same
        //when and i used on both it reutns 0000 0001 and we compare to the flag to see if is active
        return (PlayerStates.Value & flag) == flag;
    }

    public void SetPlayerState(PlayerStateFlags flag, bool isActive)
    {
        if (!IsServer)
            return;

        if(isActive)
        {
            //if the player lets say is not alive (0000 0000) we then use or to make that (0000 0001) since the flag for alive is (0000 0001)
            //this also means if the player is already alive (0000 0001) that the or operation doesnt change this 
            PlayerStates.Value |= flag;
        }
        else
        {
            //player is alive (0000 0001) which has the same flag 
            //and means that the two must be the same which would be true if we didnt do not
            //not makes the isAlive flag (1111 1110) and since that means the and will never return one this turns that state off
            PlayerStates.Value &= ~flag;
        }

    }


    [Header("PlayerName")]
    [SerializeField] protected NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player");
    [SerializeField] protected TMP_Text _playerNameText;
    protected string serverSessionId;

    [Header("Health")]
    [SerializeField] protected NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(100f);
    [SerializeField] protected NetworkVariable<float> MaxHealth = new NetworkVariable<float>(100f);
    [SerializeField] protected float serverHealthRegen = 3;
    [SerializeField] protected GameObject _healthBar;
    [SerializeField] protected Image _healthBarVisual;
    [SerializeField] protected TMP_Text _healthText;
    protected GameObject _healthUICanvas;

    [Header("Gun")]
    [SerializeField] protected bool serverIsGunHitscan = true;
    [SerializeField] protected NetworkVariable<int> CurrentAmmo = new NetworkVariable<int>(30);
    protected int _currentAmmo = 30;
    [SerializeField] protected NetworkVariable<int> MaxAmmo = new NetworkVariable<int>(30);
    [SerializeField] protected float serverFireInterval = 0.2f;
    [SerializeField] protected float serverBulletDamage = 10;
    [SerializeField] protected GameObject projectilePrefab;
    [SerializeField] protected GameObject predictedProjectilePrefab;
    [SerializeField] protected GameObject muzzleFlashPrefab;
    protected Transform __firePoint;
    protected float _nextFireTime;
    protected float serverNextFireTime;
    protected TMP_Text remainingAmmoTxt;
    protected TMP_Text maxAmmoTxt;
    protected GameObject ammoUIObject;
    protected HitscanGun playerHitscanGun;
    [SerializeField] protected GameObject BulletTrailPrefab;
    [SerializeField] protected LayerMask BulletLayerMask;

    protected int _unconfirmedClientShots = 0;


    [Header("Reload")]
    protected Image reloadCircleImage;
    [SerializeField] protected float serverReloadDuration = 2.0f;
    protected float serverReloadEndTime = 0.0f;
    protected float _reloadEndTime = 0.0f;




    [Header("Movement")]
    [SerializeField] protected float serverMoveSpeed = 5f;
    [SerializeField] protected float serverSprintSpeed = 1f;
    protected GameObject playerVisual;
    protected Rigidbody2D rb;
    protected Vector2 _moveInput;
    protected Vector2 _aimInput;
    protected PlayerControls _controls;
    protected Camera mainCamera;
    protected const float _aimAngleOffset = -90f;
    [SerializeField] protected float serverZiplineMoveSpeed = 7.5f;
    [SerializeField] protected float serverZiplineDirection = 1.0f;
    protected bool _movementInverted = false;
    protected NavMeshAgent navMeshAgent;
    protected ZoneIndex serverLastZoneIndex;
    protected bool _ziplineLerping = false;
    protected float maxAllowedSpeed;
    private Vector3 lastPosition;


    [Header("Rubberbanding")]
    protected bool allowPlayerTeleport = false;
    protected bool lerpingAbility = false;
    protected bool canRequestLerp = false;
    protected float requestedLerpDuration = 0.0f;
    protected float lerpEndTime = 0.0f;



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
    [SerializeField] protected bool IsTyping = false;
    [SerializeField] protected NetworkVariable<Team> PlayerTeam = new NetworkVariable<Team>(Team.SPECTATOR);
    private NetworkVariable<ulong> serverOwnerClientId = new NetworkVariable<ulong>();

    [Header("Scoreboard")]
    [SerializeField] protected GameObject scorebaordUI;
    protected int PlayerKills = 0;
    protected int PlayerDeaths = 0;
    protected int PlayerAssists = 0;
    

    protected List<ulong> assistingClientIds = new List<ulong>();


    [Header("Respawn")]
    protected float respawnTimeServer = 0.0f;
    protected float respawnTimeLocal = 0.0f;
    [SerializeField] private const float respawnDelay = 3f;
    public Vector3 RespawnLocation;




    private GameObject escMenuUi;



    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        PlayerProperties playerProps = GetComponent<PlayerProperties>();
        __firePoint = playerProps.firePoint;
        playerVisual = playerProps.playerVisual;
        _healthUICanvas = playerProps.uiCanvas;


        abilityUiManager = FindFirstObjectByType<AbilityUIManager>();
        _controls = new PlayerControls();


        UiProperties ui = FindFirstObjectByType<UiProperties>();
        if(ui != null)
        {
            remainingAmmoTxt = ui.remainingAmmoTxt;
            maxAmmoTxt = ui.maxAmmoTxt;
            ammoUIObject = ui.gameObject;
            reloadCircleImage = ui.reloadImage;
            ui.characterSelectObj.SetActive(false);
            scorebaordUI = ui.scoreboardUI;
            scorebaordUI.SetActive(false);
            escMenuUi = ui.escMenuUI;
            escMenuUi.SetActive(false);
        }


        playerHitscanGun = GetComponent<HitscanGun>();

        navMeshAgent = GetComponent<NavMeshAgent>();

        NetworkObject.CheckObjectVisibility = IsVisbleToClient;

    }



    private void OnEnable()
    {
        _controls.Player.Enable();
    }


    private void OnDisable()
    {
        _controls.Player.Disable();
    }

    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnPlayerNameValueChanged;
        PlayerTeam.OnValueChanged += OnPlayerTeamChanged;

        CurrentHealth.OnValueChanged += OnHealthValueChanged;
        MaxHealth.OnValueChanged += OnHealthValueChanged;

        CurrentAmmo.OnValueChanged += OnAmmoValueChanged;

        InitialiseCamera();

        if (IsServer)
        {
            CurrentHealth.Value = MaxHealth.Value;


            SetPlayerState(PlayerStateFlags.IsAlive, true);
            SetPlayerState(PlayerStateFlags.CanMove, true);
            SetPlayerState(PlayerStateFlags.IsZiplining, false);
            SetPlayerState(PlayerStateFlags.IsReloading, false);
            SetPlayerState(PlayerStateFlags.IsStunned, false);
            SetPlayerState(PlayerStateFlags.ReturnToLobby, false);
            SetDisconnectedState(false);

            serverSessionId = NetworkGameManager.instance.GetSessionIdForClient(OwnerClientId);

            //so you can still damage targets if they disconnect
            serverOwnerClientId.Value = OwnerClientId;

            serverLastZoneIndex = ZoneIndex.WorldPosToZoneIndex(transform.position);

            InterestManager.instance.SetInitialPlayerNetworkObjectZone(NetworkObject, OwnerClientId, serverLastZoneIndex);



            SetPlayerNameServerRpc(SpawnerManager.instance.GetPlayerName(OwnerClientId));
            Team t = SpawnerManager.instance.GetTeam(OwnerClientId);
            UpdatePlayerTeam(t);

            if(t == Team.BLUE)
            {
                BulletLayerMask &= ~(1 << LayerMask.NameToLayer("BlueTeam"));
            }
            else if(t == Team.RED)
            {
                BulletLayerMask &= ~(1 << LayerMask.NameToLayer("RedTeam"));
            }

            //maybe a bit too much tolerance but i dont ahve time to test
            maxAllowedSpeed = serverMoveSpeed * 4f;
            lastPosition = transform.position;
        }



        if (IsOwner)
        {
            Team t = SpawnerManager.instance.GetTeam(OwnerClientId);
            ForceUpdateMinionUIOnReconnect(t);
            ForceUpdateTowerUIOnReconnect(t);
                        
            maxAmmoTxt.text = MaxAmmo.Value.ToString();
            remainingAmmoTxt.text = CurrentAmmo.Value.ToString();

            //rotate camera for red team and join relevant vc
            if(t == Team.RED)
            {
                Camera.main.transform.Rotate(new Vector3(0, 0, 180));
                _healthUICanvas.transform.Rotate(new Vector3(0, 0, 180));
                _movementInverted = true;
                //https://docs.unity.com/en-us/engine/6000.6/manual/working-with-gameobjects/layers/and-layermasks/layermask-remove
                BulletLayerMask &= ~(1 << LayerMask.NameToLayer("RedTeam"));
                VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Red);
            }
            else if (t == Team.BLUE)
            {
                BulletLayerMask &= ~(1 << LayerMask.NameToLayer("BlueTeam"));
                VoiceChatManager.instance.SwitchChannelSafe(VoiceChatChannel.Blue);
            }
        }

        

        _currentAmmo = CurrentAmmo.Value;

        UpdateHealthBarDisplay();

        StartCoroutine(SetTeamUiColoursAndLayers());
    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnPlayerNameValueChanged;
        PlayerTeam.OnValueChanged -= OnPlayerTeamChanged;

        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MaxHealth.OnValueChanged -= OnHealthValueChanged;

        CurrentAmmo.OnValueChanged -= OnAmmoValueChanged;

        NetworkObject.CheckObjectVisibility = null;
    }

    #region OnValueChange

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
        StartCoroutine(SetTeamUiColoursAndLayers());
    }

    private void OnAmmoValueChanged(int previousValue, int newValue)
    {

        //track unconfirmed client shots that have been requested and when they ahve been confirmed by an ammo server change then remove one here
        //this stops the client ui being jittery due to constant sync issues with the local and server ammos
        if(newValue < previousValue && _unconfirmedClientShots > 0)
        {
            _unconfirmedClientShots--;
        }
        else if(newValue > previousValue)
        {
            _unconfirmedClientShots = 0;
        }

        if(previousValue < newValue)
        {
            if(reloadCircleImage != null)
            {
                reloadCircleImage.fillAmount = 0;
            }
        }

        _currentAmmo = Mathf.Max(0, newValue - _unconfirmedClientShots);

        UpdateAmmoUI();
    }


    private bool IsVisbleToClient(ulong clientId)
    {
        return InterestManager.instance.IsObjectVisibleToClient(NetworkObject, clientId);
    }

    #endregion


    #region Update Functions

    private bool lastAlive = true;
    protected virtual void Update()
    {
        //for everyone who can see the client
        bool currentAlive = IsPlayerStateActive(PlayerStateFlags.IsAlive);
        if (lastAlive != currentAlive)
        {
            ChangeDeadAppearance(currentAlive);
            lastAlive = currentAlive;
        }

        
        //reload server only saves checking rpc
        if (IsServer)
        {
            ServerUpdate();
        }

        if (IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            transform.rotation = Quaternion.Euler(Vector3.zero); //so it doesnt mess up the rotation when using the nav mesh
            return;
        }


        if (!IsOwner)
        {
            return;
        }

        HandleScoreBoardInput();
        HandleSettingsInput();

        if (escMenuUi.activeSelf)
            return;

        if (PauseManager.instance.GetPausedStatus())
        {
            HandlePauseInput();
            rb.linearVelocity = Vector2.zero;
            return;
        }


        _moveInput = _controls.Player.Move.ReadValue<Vector2>();
        _aimInput = _controls.Player.Aim.ReadValue<Vector2>();

        if(_movementInverted)
        {
            _moveInput = -_moveInput;
        }


        if (!currentAlive || IsPlayerStateActive(PlayerStateFlags.IsStunned) || IsTyping)
        {
            _moveInput = Vector2.zero;
            _aimInput = Vector2.zero;
        }


        if(!currentAlive && Time.time >= respawnTimeLocal)
        {
            RequestRespawnServerRpc();
        }

        HandleAbilityInputs();

        UpdateAbilityUI();

        HandleAimingInput();

        HandleShootingInput();

        HandleZiplineInput();

        HandlePauseInput();
    }

    protected virtual void FixedUpdate()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (IsServer)
        {
            ServerFixedUpdate();
        }

        if (IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            return;
        }


        if (!IsOwner || !IsPlayerStateActive(PlayerStateFlags.IsAlive) || IsTyping)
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

        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        //update current zone in interest manager so it knows where player is
        ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(transform.position);

        if (currentZone != serverLastZoneIndex)
        {
            InterestManager.instance.UpdatePlayerNetworkObjectZoneIndex(NetworkObject, serverOwnerClientId.Value, serverLastZoneIndex, currentZone);

            serverLastZoneIndex = currentZone;

        }

        //reloaded
        if (IsPlayerStateActive(PlayerStateFlags.IsReloading) && Time.time >= serverReloadEndTime)
        {
            ReloadAmmo();
        }

        //health regen
        if(CurrentHealth.Value < MaxHealth.Value)
        {
            CurrentHealth.Value = Mathf.Min(MaxHealth.Value, CurrentHealth.Value + serverHealthRegen * Time.deltaTime);
        }

    }
    protected virtual void ServerFixedUpdate()
    {
        if (!IsServer)
            return;

        //rubberbanding
        //note - was a late addition so is not perfect but shows core concept
        //of not allowing owner controlled transofrms to teleport wherever they want

        //if lerping rn
        if(Time.time < lerpEndTime && lerpingAbility)
        {
            lastPosition = transform.position;
            return;
        }

        //if lerp ended reset 
        if(Time.time >= lerpEndTime && lerpingAbility)
        {
            lastPosition = transform.position;
            allowPlayerTeleport = false;
            lerpingAbility = false;
            canRequestLerp = false;
            requestedLerpDuration = 0.0f;
            return;
        }


        float distanceToLastPos = Vector3.Distance(transform.position, lastPosition);

        //d = v * t
        float maxDist = (maxAllowedSpeed * Time.fixedDeltaTime);

        //rubber band player if they teleport too far
        if (distanceToLastPos > maxDist && !allowPlayerTeleport && !IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            Debug.Log("Rubberbanded back");
            TeleportPlayerOwnerRpc(lastPosition);
            lastPosition = transform.position;
            allowPlayerTeleport = false;
        }
        else
        {
            //valid position
            lastPosition = transform.position;
        }
    }

    #endregion


    #region Movement

    protected virtual void HandlePlayerMovement()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.CanMove))
            return;

        float speed = serverMoveSpeed;

        if (_controls.Player.Sprint.IsPressed())
        {
            speed += serverSprintSpeed;
        }

        rb.linearVelocity = _moveInput * speed;
    }


    private void HandleZiplineInput()
    {
        if (IsTyping || !IsPlayerStateActive(PlayerStateFlags.IsAlive) || IsPlayerStateActive(PlayerStateFlags.IsStunned))
            return;

        if (_controls.Player.Zipline.WasPressedThisFrame())
        {
            if (!CanZipline())
                return;

            //start ziplining 
            if (!IsPlayerStateActive(PlayerStateFlags.IsZiplining))
            {
                SetZipliningStateServerRpc(true);
                UpdateRigidbodyAndInterpolateEveryoneRpc(true);

                Vector3 zipPos = new Vector3(0, transform.position.y, -2);
                StartCoroutine(StartZiplineLerpPosition(zipPos, 0.3f));

                //direction on zipline based on mouse facing direction
                Vector2 forwardDir = GetForwardDirection();
                if (forwardDir.y >= 0)
                {
                    serverZiplineDirection = 1.0f;
                }
                else
                {
                    serverZiplineDirection = -1.0f;
                }

            }
            else
            {
                GetOffZipline();
            }

        }


        //reached end of zipline
        if (IsPlayerStateActive(PlayerStateFlags.IsZiplining))
        {
            if (PlayerTeam.Value == Team.BLUE)
            {
                if (transform.position.y >= ZiplineManager.instance.GetYCutOffValueForBlueZipline())
                {
                    GetOffZipline();
                }
            }
            else if (PlayerTeam.Value == Team.RED)
            {
                if (transform.position.y <= ZiplineManager.instance.GetYCutOffValueForRedZipline())
                {
                    GetOffZipline();
                }
            }


            _moveInput = new Vector2(0, serverZiplineDirection);

            rb.linearVelocity = _moveInput * serverZiplineMoveSpeed;
        }



    }


    //valid zipline ?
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
        Vector3 offPos = new Vector3(0, transform.position.y, 0);
        StartCoroutine(StartZiplineLerpPosition(offPos, 0.1f));

        SetZipliningStateServerRpc(false);
        UpdateRigidbodyAndInterpolateEveryoneRpc(false);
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


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }


    [Rpc(SendTo.Server)]
    public void UpdateIfPlayerCanMoveServerRpc(bool canMove)
    {
        SetPlayerState(PlayerStateFlags.CanMove, canMove);
    }

    public void UpdateIfPlayerCanMove(bool canMove)
    {
        if (!IsServer)
            return;

        SetPlayerState(PlayerStateFlags.CanMove, canMove);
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


    //if we have a different parent allow weird teleport things to happen
    public void SetParentNetworkObject(NetworkObjectReference obj)
    {
        if (!IsServer)
            return;

        allowPlayerTeleport = true;

        if (obj.TryGet(out NetworkObject targetNetworkObject))
        {
            GetComponent<NetworkObject>().TrySetParent(targetNetworkObject);
        }
    }



    public void ClearParentNetworkObject()
    {
        if (!IsServer)
            return;

        allowPlayerTeleport = false;

        GetComponent<NetworkObject>().TrySetParent((Transform)null);
    }



    [Rpc(SendTo.Owner)]
    public void SetLocalPlayerPositionOwnerRpc(Vector3 localPosition)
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
        SetPlayerState(PlayerStateFlags.IsZiplining, onZipline);
        SetPlayerState(PlayerStateFlags.CanMove, !onZipline);
    }


    //lerp position over time
    protected virtual IEnumerator StartAbilityLerpPosition(Vector3 targetPosition, float duration)
    {
        RequestEnableLerpingAbilityServerRpc();

        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            //if pause dont lerp  thats also why we use elapsed time
            if (PauseManager.instance.GetPausedStatus())
            {
                yield return null;
                continue;
            }

            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.position = targetPosition;

        UpdateIfPlayerCanMoveServerRpc(true);

        OnLerpPositionComplete();
    }


    //if the player is not in the position to have a lerp request avialbale dont let them
    [Rpc(SendTo.Server)]
    private void RequestEnableLerpingAbilityServerRpc()
    {
        if (!canRequestLerp)
            return;

        lerpingAbility = true;
        //with buffer
        lerpEndTime = Time.time + requestedLerpDuration + 0.2f;
    }





    //lerp off zipline
    protected virtual IEnumerator StartZiplineLerpPosition(Vector3 targetPosition, float duration)
    {
        //cant double lerp off and go underground        
        if(_ziplineLerping)
        {
            yield break;
        }

        _ziplineLerping = true;

        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            if (PauseManager.instance.GetPausedStatus())
            {
                yield return null;
            }

            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.position = targetPosition;

        _ziplineLerping = false;
    }

    public void SetDisconnectedState(bool isDisconnected)
    {
        if (!IsServer)
            return;


        SetPlayerState(PlayerStateFlags.IsDisconnected, isDisconnected);

        if(isDisconnected)
        {
            //set the disconnected players spawn location as their intended nav mesh target
            navMeshAgent.enabled = !PauseManager.instance.GetPausedStatus();
            if (navMeshAgent != null && navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
            {
                navMeshAgent.SetDestination(RespawnLocation);
            }
            if(IsPlayerStateActive(PlayerStateFlags.IsZiplining))
            {
                GetOffZipline();
            }
        }
        else
        {
            navMeshAgent.enabled = false;
            Vector3 pos = new Vector3(transform.position.x, transform.position.y, 0);
            TeleportPlayerOwnerRpc(pos);
        }
    }


    //turn on the nav mesh movement if disconnected
    public void ToggleNavMeshOnPause(bool isPaused)
    {
        if (!IsServer || !IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
            return;

        navMeshAgent.enabled = !isPaused;

        if(!isPaused)
        {
            navMeshAgent.destination = RespawnLocation;
        }
    }

    [Rpc(SendTo.Server)]
    public void RequestChangeInDisconnectedStateServerRpc(bool isDisconnected)
    {
        SetDisconnectedState(isDisconnected);
    }

    [Rpc(SendTo.Server)]
    public void ToggleReadyServerRpc()
    {
        SetPlayerState(PlayerStateFlags.ReturnToLobby, !IsPlayerStateActive(PlayerStateFlags.ReturnToLobby));
        GameWinDetection.instance.CheckAllReady();
    }


    public bool GetReturnToLobbyState()
    {
        return IsPlayerStateActive(PlayerStateFlags.ReturnToLobby);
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



    #endregion


    #region Gun

    private void HandleAimingInput()
    {
        if (IsTyping || !IsPlayerStateActive(PlayerStateFlags.IsAlive) || IsPlayerStateActive(PlayerStateFlags.IsStunned))
            return;

        float distanceFromCamera = Mathf.Abs(Camera.main.transform.position.z - transform.position.z);

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(_aimInput.x, _aimInput.y, distanceFromCamera));

        Vector2 direction = (Vector2)mouseWorld - (Vector2)transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + _aimAngleOffset;

        playerVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    protected virtual void HandleShootingInput()
    {
        if (IsTyping || !IsPlayerStateActive(PlayerStateFlags.IsAlive) || IsPlayerStateActive(PlayerStateFlags.IsZiplining) || IsPlayerStateActive(PlayerStateFlags.IsStunned))
            return;

        if (IsPlayerStateActive(PlayerStateFlags.IsReloading))
        {
            UpdateReloadUI();
            return;
        }


        if (_controls.Player.Reload.WasPressedThisFrame() && _currentAmmo != MaxAmmo.Value)
        {
            _reloadEndTime = Time.time + serverReloadDuration;

            RequestStartReloadServerRpc();

            return;
        }

        if (_controls.Player.FireWeapon.IsPressed())
        {
            if (Time.time < _nextFireTime)
                return;

            ShootInputPressed();
        }
    }

    protected virtual void ReloadAmmo()
    {
        CurrentAmmo.Value = MaxAmmo.Value;
        SetPlayerState(PlayerStateFlags.IsReloading, false);
    }

    protected virtual void ShootInputPressed()
    {
       
        _nextFireTime = Time.time + serverFireInterval;

        //client ammo
        _unconfirmedClientShots++;
        _currentAmmo--;
        UpdateAmmoUI();

        //local ammo for ui but server still holds authority over actual ammo count
        if (_currentAmmo <= 0)
        {
            _reloadEndTime = Time.time + serverReloadDuration;

            RequestStartReloadServerRpc();
        }

        //create bullet trail
        GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, __firePoint.position, __firePoint.rotation);
        if (temp == null)
            return;

        TrailRenderer trail = temp.GetComponent<TrailRenderer>();
        RaycastHit2D hit = Physics2D.Raycast(__firePoint.position, __firePoint.rotation * Vector2.up, float.MaxValue, BulletLayerMask);

        //local (no delay)
        StartCoroutine(SpawnTrail(trail, hit.point));
        AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);

        //request fire
        RequestFireServerRpc(__firePoint.position, __firePoint.rotation, BulletLayerMask);
    }


    [Rpc(SendTo.SpecifiedInParams)]
    protected void SpawnBulletTrailNotOwnerRpc(Vector2 hitPoint, RpcParams param)
    {
        GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, __firePoint.position, __firePoint.rotation);
        if (temp == null)
            return;
        TrailRenderer trail = temp.GetComponent<TrailRenderer>();
        StartCoroutine(SpawnTrail(trail, hitPoint));
        AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    //create the trail and move it beyween the hit points
    protected void SpawnRicochetBulletTrailNotOwnerRpc(NetworkObjectReference[] hitPoint, RpcParams param)
    {
        GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, __firePoint.position, __firePoint.rotation);
        if (temp == null)
            return;
        TrailRenderer trail = temp.GetComponent<TrailRenderer>();

        List<NetworkObject> hitObjects = new List<NetworkObject>();

        for (int i = 0; i < hitPoint.Length; i++)
        {
            if (hitPoint[i].TryGet(out NetworkObject netObj))
            {
                hitObjects.Add(netObj);
            }
        }
        

        StartCoroutine(SpawnRicochetTrail(trail, hitObjects));
        AudioManager.instance.PlayLocalAudio(AudioManager.SoundType.GUNSHOT);
    }



    //https://www.youtube.com/watch?v=cI3E7_f74MA
    //bullet trail from spawn point to hit point over itme
    protected IEnumerator SpawnTrail(TrailRenderer trail, Vector2 hitPoint)
    {
        float time = 0;
        Vector3 startPos = trail.transform.position;

        float maxTrailLerpTime = 1.0f;

        while (time < maxTrailLerpTime)
        {
            if (PauseManager.instance.GetPausedStatus())
            {
                yield return null;
            }

            trail.transform.position = Vector3.Lerp(startPos, hitPoint, time);
            time += Time.deltaTime / trail.time;

            yield return null;
        }

        trail.transform.position = hitPoint;

        ObjectPoolingManager.ReturnObjectToPool(trail.gameObject);
    }

    protected IEnumerator SpawnRicochetTrail(TrailRenderer trail, List<NetworkObject> hitPoints)
    {
        float time = 0;
        Vector3 startPos = trail.transform.position;

        float maxTrailLerpTime = 1.0f;


        //move trail from hit point to hit point
        for (int i = 0; i < hitPoints.Count; i++)
        {
            if(i > 0)
            {
                time = 0;
                if (hitPoints[i] == null)
                {
                    yield break;
                }
                startPos = hitPoints[i - 1].transform.position;
            }

            //lerp from one position to antoher
            while (time < maxTrailLerpTime)
            {
                if (PauseManager.instance.GetPausedStatus())
                {
                    yield return null;
                }

                if (hitPoints[i] == null)
                {
                    yield break;
                }

                trail.transform.position = Vector3.Lerp(startPos, hitPoints[i].transform.position, time);
                time += Time.deltaTime / trail.time;

                yield return null;
            }

            //set to final positionand go to lerping to next hit point

            if (hitPoints[i] == null)
            {
                yield break;
            }

            trail.transform.position = hitPoints[i].transform.position;
        }

        ObjectPoolingManager.ReturnObjectToPool(trail.gameObject);
    }




    [Rpc(SendTo.Server)]
    protected virtual void RequestFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, int mask)
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < serverNextFireTime || CurrentAmmo.Value <= 0)
            return;

        if (serverIsGunHitscan)
        {
            FireHitscanWeapon(spawnPosition, spawnRotation);

            RaycastHit2D hit = Physics2D.Raycast(spawnPosition, spawnRotation * Vector2.up, float.MaxValue, mask);
            SpawnBulletTrailNotOwnerRpc(hit.point, RpcTarget.Not(OwnerClientId, RpcTargetUse.Temp));
            return;
        }
        FireProjectileWeapon(spawnPosition, spawnRotation);
    }

    [Rpc(SendTo.Server)]
    protected virtual void RequestBurstFireServerRpc(Vector3 spawnPosition, Quaternion spawnRotation, int mask)
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < serverNextFireTime || CurrentAmmo.Value <= 0)
            return;

        if (serverIsGunHitscan)
        {
            FireHitscanWeaponBurst(spawnPosition, spawnRotation);
            RaycastHit2D hit = Physics2D.Raycast(spawnPosition, spawnRotation * Vector2.up, float.MaxValue, mask);
            SpawnBulletTrailNotOwnerRpc(hit.point, RpcTarget.Not(OwnerClientId, RpcTargetUse.Temp));
            return;
        }
        FireProjectileWeaponBurst(spawnPosition, spawnRotation);
    }


    protected virtual Transform FireHitscanWeapon(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        serverNextFireTime = Time.time + (serverFireInterval * 0.95f);

        Vector2 direction = spawnRotation * Vector2.up;

        ShootBullet();

        return playerHitscanGun.Shoot(spawnPosition, direction, serverBulletDamage, this, OwnerClientId, BulletLayerMask, debuffType);
    }

    protected virtual Transform FireHitscanWeaponBurst(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        serverNextFireTime = Time.time + (serverFireInterval * 0.95f);

        Vector2 direction = spawnRotation * Vector2.up;


        ShootBullet();

        return playerHitscanGun.Shoot(spawnPosition, direction, serverBulletDamage, this, OwnerClientId, BulletLayerMask, debuffType);
    }


    protected virtual NetworkObject FireProjectileWeapon(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        serverNextFireTime = Time.time + (serverFireInterval * 0.95f);
        GameObject projectile = ObjectPoolingManager.InstantiatePooledObject(projectilePrefab, spawnPosition, spawnRotation, true);
        if (projectile == null)
            return null;
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, serverBulletDamage);
        projectileData.ApplyDebuff(debuffType);
        SpawnMuzzleFlashEveryoneRpc(spawnPosition, spawnRotation);
        ShootBullet();

        return projectile.GetComponent<NetworkObject>();
    }

    protected virtual NetworkObject FireProjectileWeaponBurst(Vector3 spawnPosition, Quaternion spawnRotation, Type debuffType = null)
    {
        serverNextFireTime = Time.time + (serverFireInterval * 0.95f);
        GameObject projectile = ObjectPoolingManager.InstantiatePooledObject(projectilePrefab, spawnPosition, spawnRotation, true);
        if (projectile == null)
            return null;
        NetworkProjectile projectileData = projectile.GetComponent<NetworkProjectile>();
        projectileData.Initialise(OwnerClientId, serverBulletDamage);
        projectileData.ApplyDebuff(debuffType);
        SpawnMuzzleFlashEveryoneRpc(spawnPosition, spawnRotation);
        ShootBullet();

        return projectile.GetComponent<NetworkObject>();
    }





    [Rpc(SendTo.Everyone)]
    private void SpawnMuzzleFlashEveryoneRpc(Vector3 spawnPosition, Quaternion spawnRotation)
    {
        GameObject muzzleFlash = Instantiate(muzzleFlashPrefab, spawnPosition, spawnRotation);
        BriefVisual muzzleFlashData = muzzleFlash.GetComponent<BriefVisual>();
        muzzleFlashData.SetTransformPositonPoint(__firePoint);
    }

    public void ShootBullet()
    {
        if (!IsServer)
            return;

        CurrentAmmo.Value--;

        if (CurrentAmmo.Value == 0)
        {
            serverReloadEndTime = Time.time + (serverReloadDuration * 0.95f);
            SetPlayerState(PlayerStateFlags.IsReloading, true);
        }
    }

    [Rpc(SendTo.Server)]
    public void RequestStartReloadServerRpc()
    {
        serverReloadEndTime = Time.time + (serverReloadDuration * 0.95f);
        SetPlayerState(PlayerStateFlags.IsReloading, true);
    }

    #endregion


    #region Abilities

    private void HandleAbilityInputs()
    {
        if (IsTyping || !IsPlayerStateActive(PlayerStateFlags.IsAlive) || IsPlayerStateActive(PlayerStateFlags.IsZiplining) || IsPlayerStateActive(PlayerStateFlags.IsStunned))
            return;

        if(_controls.Player.Ability1.WasPressedThisFrame() && Time.time >= abilityOneOffCooldownLocal)
        {
            RequestUseAbilityOneServerRpc();
        }
    
        if(_controls.Player.Ability2.WasPressedThisFrame() && Time.time >= abilityTwoOffCooldownLocal)
        {
            RequestUseAbilityTwoServerRpc();
        }
    
        if(_controls.Player.Ability3.WasPressedThisFrame() && Time.time >= abilityThreeOffCooldownLocal)
        {
            RequestUseAbilityThreeServerRpc();
        }
    
        if(_controls.Player.Ability4.WasPressedThisFrame() && Time.time >= abilityFourOffCooldownLocal)
        {
            RequestUseAbilityFourServerRpc();
        }
    
    }


    [Rpc(SendTo.Server)]
    private void RequestUseAbilityOneServerRpc()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < AbilityOneOffCooldownServer)
            return;

        AbilityOneOffCooldownServer = Time.time + (AbilityOneCooldown * 0.95f);

        UseAbilityOne();

        UpdateLocalAbilityOneTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityTwoServerRpc()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < AbilityTwoOffCooldownServer)
            return;

        AbilityTwoOffCooldownServer = Time.time + (AbilityTwoCooldown * 0.95f);

        UseAbilityTwo();

        UpdateLocalAbilityTwoTimeOwnerRpc();
    }

    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityThreeServerRpc()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < AbilityThreeOffCooldownServer)
            return;

        AbilityThreeOffCooldownServer = Time.time + (AbilityThreeCooldown * 0.95f);

        UseAbilityThree();

        UpdateLocalAbilityThreeTimeOwnerRpc();
    }


    [Rpc(SendTo.Server)]
    protected void RequestUseAbilityFourServerRpc()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) || Time.time < AbilityFourOffCooldownServer)
            return;

        AbilityFourOffCooldownServer = Time.time + (AbilityFourCooldown * 0.95f);

        UseAbilityFour();

        UpdateLocalAbilityFourTimeOwnerRpc();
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


    #endregion


    #region UI

    [Rpc(SendTo.Server)]
    private void SetPlayerNameServerRpc(FixedString64Bytes newName)
    {
        PlayerName.Value = newName;
    }

    public void UpdatePlayerTeam(Team newTeam)
    {
        PlayerTeam.Value = newTeam;
    }


    public void SetPlayerTeam(Team newTeam)
    {
        if (!IsServer)
            return;

        PlayerTeam.Value = newTeam;
    }



    //sets the ui colours based on player team
    private IEnumerator SetTeamUiColoursAndLayers()
    {
        
        while(SpawnerManager.instance == null || !SpawnerManager.instance.HasPlayerInfoTeamSynced())
        {
            yield return null;
        }


        Team playerTeam = Team.SPECTATOR;


        if (IsPlayerStateActive(PlayerStateFlags.IsDisconnected))
        {
            playerTeam = SpawnerManager.instance.GetTeam(serverOwnerClientId.Value);
        }
        else
        {
            playerTeam = SpawnerManager.instance.GetTeam(OwnerClientId);
        }


        if(playerTeam == Team.RED)
        {
            gameObject.layer = LayerMask.NameToLayer("RedTeam");
        }
        else if(playerTeam == Team.BLUE)
        {
            gameObject.layer = LayerMask.NameToLayer("BlueTeam");
        }


        Color red = new Color32(255, 30, 30, 255);
        Color blue = new Color32(30, 30, 255, 255);

        if (IsOwner)
        {
            _playerNameText.color = Color.white;
            _healthBarVisual.color = Color.white;
            _healthText.color = red;
            yield break;
        }

        Team team = Team.SPECTATOR;

        //this should exist since this function is only called during on netowrk spawn which should be whislt playerspawnermanager
        //i still kicking about but check just in case

        //get the team of the current player not the owner
        team = SpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);


        if (team == Team.RED)
        {
            _healthUICanvas.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 180));
        }


        if (team == playerTeam)
        {
            _playerNameText.color = Color.white;
            _healthBarVisual.color = Color.white;
            _healthText.color = red;
        }
        else
        {
            _playerNameText.color = red;
            _healthBarVisual.color = red;
            _healthText.color = Color.white;
        }



        if(team == Team.SPECTATOR)
        {
            if(playerTeam == Team.BLUE)
            {
                _playerNameText.color = blue;
                _healthBarVisual.color = blue;
                _healthText.color = Color.white;
            }
            else if(playerTeam == Team.RED)
            {
                _playerNameText.color = red;
                _healthBarVisual.color = red;
                _healthText.color = Color.white;
            }
        }


    }



    private void UpdateHealthBarDisplay()
    {
        _playerNameText.text = PlayerName.Value.ToString();

        int health = Mathf.CeilToInt(CurrentHealth.Value);

        _healthText.text = health.ToString();

        Vector3 newHealthBarScale = new Vector3(CurrentHealth.Value / MaxHealth.Value, 1f, 1f);

        _healthBar.transform.localScale = newHealthBarScale;
    }


    protected void UpdateAmmoUI()
    {
        if (!IsOwner)
            return;


        if (remainingAmmoTxt != null)
        {
            remainingAmmoTxt.text = _currentAmmo.ToString();
        }
    }


    private void ForceUpdateTowerUIOnReconnect(Team team)
    {
        if (!IsOwner)
            return;


        NetworkTower[] towers = FindObjectsByType<NetworkTower>(FindObjectsSortMode.None);

        for (int i = 0; i < towers.Length; i++)
        {
            towers[i].SetHealthBarAndPlayerNameColour(team);
        }
    }



    //only really useful for players that reconnect and rejoin 
    private void ForceUpdateMinionUIOnReconnect(Team team)
    {
        if (!IsOwner)
            return;

        NetworkMinion[] minions = FindObjectsByType<NetworkMinion>(FindObjectsSortMode.None);

        for (int i = 0; i < minions.Length; i++)
        {
            minions[i].SetHealthBarColour(team);
        }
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

    protected void UpdateReloadUI()
    {
        if (reloadCircleImage == null)
            return;

        //fill circles up
        if (IsServer)
        {
            reloadCircleImage.fillAmount = 1 - Mathf.Clamp01((serverReloadEndTime - Time.time) / serverReloadDuration);
            return;
        }
        reloadCircleImage.fillAmount = 1 - Mathf.Clamp01((_reloadEndTime - Time.time) / serverReloadDuration);
    }


    #endregion


    #region Health

    [Rpc(SendTo.Server)]
    private void RequestRespawnServerRpc()
    {
        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive) && Time.time >= respawnTimeServer)
        {
            RespawnServerRpc();
        }
    }

    public bool TakeDamage(float damage, NetworkPlayerCharacter shooter)
    {
        if (!IsServer)
            return false;

        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive))
            return false;

        ulong shooterClientId = shooter.OwnerClientId;

        assistingClientIds.Add(shooterClientId);

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            KillPlayer();

            PlayerDeaths++;

            shooter.AddKill();

            FindAssistors(shooterClientId, false);

            ScoreboardManager.instance.UpdateScoreboardEntryEveryoneRpc(OwnerClientId, PlayerKills, PlayerDeaths, PlayerAssists);

            ScoreboardManager.instance.UpdateScoreboardEntryEveryoneRpc(shooterClientId, shooter.GetKills(), shooter.GetDeaths(), shooter.GetAssists());

            //flipped to current team val
            Color32 txtColour = PlayerTeam.Value == Team.BLUE ? Color.softRed : Color.cyan;

            ChatManager.instance.SendPlayerKillMessage(shooter.GetPlayerName(), PlayerName.Value, txtColour);

            UpdateCameraFollowTargetOwnerRpc(shooter.GetComponent<NetworkObject>());

            return true;
        }
        return false;
    }



    public bool TakeDamage(float damage, NetworkObject shooter)
    {
        if (!IsServer)
            return false;

        if (!IsPlayerStateActive(PlayerStateFlags.IsAlive))
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            KillPlayer();

            PlayerDeaths++;

            FindAssistors(OwnerClientId, true);

            ScoreboardManager.instance.UpdateScoreboardEntryEveryoneRpc(OwnerClientId, PlayerKills, PlayerDeaths, PlayerAssists);

            Color32 txtColour = PlayerTeam.Value == Team.BLUE ? Color.softRed : Color.cyan;

            string name = shooter.name.Replace("(Clone)", "");

            ChatManager.instance.SendPlayerKillMessage(name, PlayerName.Value, txtColour);

            UpdateCameraFollowTargetOwnerRpc(shooter);

            return true;
        }
        return false;
    }

    public float GetCurrentHealth()
    {
        return CurrentHealth.Value;
    }

    public void AddHealth(float amount)
    {
        if (!IsServer)
            return;

        CurrentHealth.Value = Mathf.Min(MaxHealth.Value, CurrentHealth.Value + amount);
    }

    private void KillPlayer()
    {
        if (!IsServer)
            return;

        //show them whole map so camera follows 
        InterestManager.instance.MakePLayerSeeWholeMap(OwnerClientId, true);

        SetPlayerState(PlayerStateFlags.IsAlive, false);

        if (IsPlayerStateActive(PlayerStateFlags.IsZiplining))
        {
            GetOffZipline();
            SetPlayerState(PlayerStateFlags.IsZiplining, false);
        }

        allowPlayerTeleport = true;

        TeleportPlayerOwnerRpc(RespawnLocation);

        ChangeDeadAppearance(false);

        respawnTimeServer = Time.time + (respawnDelay * 0.95f);

        UpdateLocalRespawnTimeOwnerRpc();
    }


    //hides player
    private void ChangeDeadAppearance(bool isAlive)
    {
        _healthUICanvas.SetActive(isAlive);
        SpriteRenderer[] sr = GetComponentsInChildren<SpriteRenderer>();

        for(int i = 0; i < sr.Length; i++)
        {
            sr[i].enabled = isAlive;
        }
    }



    [Rpc(SendTo.Owner)]
    private void UpdateLocalRespawnTimeOwnerRpc()
    {
        respawnTimeLocal = Time.time + respawnDelay;
    }

    [Rpc(SendTo.Server)]
    private void RespawnServerRpc()
    {
        CurrentHealth.Value = MaxHealth.Value;
        SetPlayerState(PlayerStateFlags.IsAlive, true);
        //telport again to be safe
        allowPlayerTeleport = true;
        TeleportPlayerOwnerRpc(RespawnLocation);
        ChangeDeadAppearance(true);
        InterestManager.instance.MakePLayerSeeWholeMap(OwnerClientId, false);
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

    public bool GetIsAlive()
    {
        return IsPlayerStateActive(PlayerStateFlags.IsAlive);
    }

    #endregion


    #region Other
    public ulong GetServerOwnerClientId()
    {
        return serverOwnerClientId.Value;
    }

    public void SetServerOwnerClientId(ulong clientId)
    {
        if (!IsServer)
            return;

        serverOwnerClientId.Value = clientId;
    }

    public string GetSessionIdForPlayer()
    {
        return serverSessionId;
    }


    private void HandlePauseInput()
    {
        if (IsTyping)
            return;

        if (_controls.Player.Pause.WasPressedThisFrame())
        {
            PauseManager.instance.RequestPauseToggleServerRpc();
        }
    }



    private void HandleScoreBoardInput()
    {
        if (!IsOwner)
            return;

        scorebaordUI.SetActive(_controls.Player.Scoreboard.IsPressed());

    }

    private void HandleSettingsInput()
    {
        if (!IsOwner)
            return;

        if(_controls.Player.Settings.WasPressedThisFrame())
        {
            escMenuUi.SetActive(!escMenuUi.activeSelf);
        }
        

    }


    public int GetKills()
    {
        return PlayerKills;
    }

    public int GetDeaths()
    {
        return PlayerDeaths;
    }
    public int GetAssists()
    {
        return PlayerAssists;
    }


    //finds the assistors for a kill
    public void FindAssistors(ulong shooterId, bool ignoreShooterId)
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter[] npcs = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        for(int i = 0; i < npcs.Length; i++)
        {
            if (!ignoreShooterId && npcs[i].OwnerClientId == shooterId)
                continue;

            if (assistingClientIds.Contains(npcs[i].OwnerClientId))
            {
                npcs[i].AddAssist();
                ScoreboardManager.instance.UpdateScoreboardEntryEveryoneRpc(npcs[i].OwnerClientId, npcs[i].GetKills(), npcs[i].GetDeaths(), npcs[i].GetAssists());
            }
        }

    }



    public void AddKill()
    {
        if (!IsServer)
            return;

        PlayerKills++;
    }

    public void AddDeath()
    {
        if (!IsServer)
            return;

        PlayerDeaths++;
    }

    public void AddAssist()
    {
        if (!IsServer)
            return;

        PlayerAssists++;
    }

    #endregion


}