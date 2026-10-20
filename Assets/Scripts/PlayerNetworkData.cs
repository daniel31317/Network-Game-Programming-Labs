using Assets.Scripts;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerNetworkData : NetworkBehaviour
{

    [SerializeField] private TMP_Text playerInfoText;

    public NetworkVariable<FixedString64Bytes> PlayerName =
        new NetworkVariable<FixedString64Bytes>("Player");

    public NetworkVariable<int> Health =
        new NetworkVariable<int>(100);

    public NetworkVariable<int> Score =
        new NetworkVariable<int>(0);

    public NetworkVariable<Color32> AssignedColour =
        new NetworkVariable<Color32>(Color.white);

    public NetworkVariable<Vector3> AssignedSpawn =
        new NetworkVariable<Vector3>(Vector3.zero);

    public NetworkVariable<float> FacingAngle =
        new NetworkVariable<float>(0f);

    public NetworkVariable<bool> IsAlive =
        new NetworkVariable<bool>(true);
    public NetworkVariable<bool> IsReady =
        new NetworkVariable<bool>(false);

    public NetworkVariable<float> RespawnTime =
        new NetworkVariable<float>(0f);

    public NetworkVariable<float> InvincibleTime =
        new NetworkVariable<float>(0f);

    public NetworkVariable<bool> IsTyping =
        new NetworkVariable<bool>(false);

    public NetworkVariable<bool> IsPlaying =
        new NetworkVariable<bool>(false);



    [SerializeField] private GameObject playerVisual;

    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private float invincibleDelay = 2f;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = playerVisual.GetComponent<SpriteRenderer>();
    }


    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnNameChanged;
        Health.OnValueChanged += OnIntValueChanged;
        Score.OnValueChanged += OnIntValueChanged;
        AssignedColour.OnValueChanged += OnColourChanged;
        FacingAngle.OnValueChanged += OnFacingAngleChanged;
        IsAlive.OnValueChanged += OnAliveChange;
        IsPlaying.OnValueChanged += OnPlayingChanged;

        UpdateSpriteRendererColour(AssignedColour.Value);
        UpdatePlayerDisplay();
        UpdateAliveDisplay();
        ApplyFacingAngle(FacingAngle.Value);

       

        if (!IsOwner)
        {
            return;
        }




        NetworkGameManager gameManager =
            FindFirstObjectByType<NetworkGameManager>();

        string requestedName = gameManager.GetPlayerName();

        if (string.IsNullOrWhiteSpace(requestedName))
            requestedName = $"Player {OwnerClientId}";

        SetPlayerNameRpc(new FixedString64Bytes(requestedName));

        RegisterSessionRpc(new FixedString64Bytes(gameManager.GetSessionId()));
    }


    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnNameChanged;
        Health.OnValueChanged -= OnIntValueChanged;
        Score.OnValueChanged -= OnIntValueChanged;
        AssignedColour.OnValueChanged -= OnColourChanged;
        FacingAngle.OnValueChanged -= OnFacingAngleChanged;
        IsAlive.OnValueChanged -= OnAliveChange;
        IsPlaying.OnValueChanged -= OnPlayingChanged;
    }

    private void OnNameChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnIntValueChanged(int previousValue, int newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnFacingAngleChanged(float oldAngle, float newAngle)
    {
        if (IsOwner)
            return;
        ApplyFacingAngle(newAngle);
    }


    private void OnAliveChange(bool oldBool, bool newBool)
    {
        UpdatePlayerDisplay();
        UpdateAliveDisplay();
    }

    private void OnColourChanged(Color32 previousValue, Color32 newValue)
    {
        UpdateSpriteRendererColour(newValue);
    }

    private void ApplyFacingAngle(float angle)
    {
        if (playerVisual == null)
            return;
        playerVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void UpdatePlayerDisplay()
    {
        if (playerInfoText == null)
            return;

        string status = "Alive";

        if (!IsAlive.Value)
        {
            status = "Dead";
        }

        playerInfoText.text =
            $"{PlayerName.Value}\n" +
            $"HP: {Health.Value}\n" +
            $"Score: {Score.Value}\n" +
            status;
    }

    private void UpdateAliveDisplay()
    {
        if (playerVisual != null)
            playerVisual.gameObject.SetActive(IsAlive.Value);
    }

    private void UpdateServerPlayerRecord()
    {
        if (!IsServer) return;
        NetworkGameManager gameManager = FindFirstObjectByType<NetworkGameManager>();

        if (gameManager == null) return;

        gameManager.UpdatePlayerRecord(OwnerClientId, PlayerName.Value.ToString(), Score.Value);
    }

    [Rpc(SendTo.Server)]
    private void RegisterSessionRpc(FixedString64Bytes sessionId)
    {
        NetworkGameManager gameManager =
        FindFirstObjectByType<NetworkGameManager>();

        if (gameManager == null) return;

        gameManager.RegisterPlayerSession(OwnerClientId, sessionId.ToString());
    }


    [Rpc(SendTo.Server)]
    private void SetPlayerNameRpc(FixedString64Bytes newName)
    {
        string value = newName.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {OwnerClientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        PlayerName.Value = new FixedString64Bytes(value);

        UpdateServerPlayerRecord();
    }

    public bool TakeDamage(int damage, PlayerNetworkData shooter)
    {
        if (!IsServer)
            return false;

        if (!IsAlive.Value)
            return false;

        if ((float)NetworkManager.ServerTime.Time <= InvincibleTime.Value)
            return false;

        Health.Value = Mathf.Max(Health.Value - damage, 0);

        if (Health.Value == 0)
        {
            IsAlive.Value = false;

            RespawnTime.Value = (float)NetworkManager.ServerTime.Time + respawnDelay;

            UpdateCameraFollowTargetClientRpc(shooter.GetComponent<NetworkObject>());

            return true;
        }


        return false;

    }

    public void SetPlaying()
    {
        if (!IsServer) return;
        IsPlaying.Value = true;
    }

    [Rpc(SendTo.Server)]
    private void RespawnRpc()
    {
        TeleportPlayerRpc(AssignedSpawn.Value);
        Health.Value = 100;
        IsAlive.Value = true;
        InvincibleTime.Value = (float)NetworkManager.ServerTime.Time + invincibleDelay;
        UpdateCameraFollowTargetClientRpc(GetComponent<NetworkObject>());
    }


    [Rpc(SendTo.Owner)]
    private void TeleportPlayerRpc(Vector3 position)
    {
        transform.position = position;
    }


    [Rpc(SendTo.Server)]
    public void UpdateTypingStatusRpc(bool isTyping)
    {
        IsTyping.Value = isTyping;
    }


    [Rpc(SendTo.Owner)]
    private void UpdateCameraFollowTargetClientRpc(NetworkObjectReference followNetworkObjectRef)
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

    private void UpdateRespawnDisplay()
    {
        if (playerInfoText == null)
            return;

        if (IsAlive.Value)
            return;

        float remainingTime = RespawnTime.Value - (float)NetworkManager.ServerTime.Time;

        int secondsRemaining = Mathf.CeilToInt(remainingTime);

        secondsRemaining = Mathf.Max(secondsRemaining, 0);

        playerInfoText.text =
         $"{PlayerName.Value}\n" +
         $"HP: {Health.Value}\n" +
         $"Score: {Score.Value}\n" +
         $"DEAD\n" +
         $"Respawn in {secondsRemaining}";
    }


    public void RestorePlayerData(PlayerData data)
    {
        if (!IsServer) return;
        Score.Value = data.Score;
    }

    public void SetSpawnPositionAndTeleport(Vector3 spawnPosition)
    {
        if (!IsServer) return;
        AssignedSpawn.Value = spawnPosition;
        TeleportPlayerRpc(AssignedSpawn.Value);
    }


    public void SetAssignedColour(Color32 colour)
    {
        if (IsServer)
            AssignedColour.Value = colour;
    }

    public void UpdateSpriteRendererColour(Color32 colour)
    {
        if(spriteRenderer != null)
        {
            spriteRenderer.color = colour;
        }
    }


    public void AddScore(int amount)
    {
        if (!IsServer)
            return;
        Score.Value += amount;

        UpdateServerPlayerRecord();
    }

    [Rpc(SendTo.Server)]
    public void SetFacingAngleRpc(float angle)
    {
        FacingAngle.Value = angle;
    }

    [Rpc(SendTo.Server)]
    public void ToggleReadyRpc()
    {
        NetworkGameManager gameManager =
            FindFirstObjectByType<NetworkGameManager>();
        if (gameManager == null || gameManager.RoundStarted)
            return;

        IsReady.Value = !IsReady.Value;
        gameManager.CheckAllPlayersReady();
    }

    private void OnPlayingChanged(bool previousValue, bool newValue)
    {
        ReadyUp[] buttons = GameObject.FindObjectsByType<ReadyUp>(FindObjectsSortMode.None);

        Debug.Log($"[RPC Called] Is Server: {NetworkManager.Singleton.IsServer}. Found {buttons.Length} buttons.");

        foreach (ReadyUp b in buttons)
        {
            b.gameObject.SetActive(false);
        }   
    }


    private void Update()
    {

        if(!IsAlive.Value)
 {
            UpdateRespawnDisplay();
        }

        if (!IsServer)
            return;

        if (!IsAlive.Value && (float)NetworkManager.ServerTime.Time >= RespawnTime.Value)
        {
            RespawnRpc();
        }

        if (IsOwner && Keyboard.current != null &&
        Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            ToggleReadyRpc();
        }
    }

}
