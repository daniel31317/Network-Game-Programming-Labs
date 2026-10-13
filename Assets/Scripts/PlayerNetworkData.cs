using System.Collections;
using System.Collections.Generic;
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

    public NetworkVariable<float> RespawnTime =
        new NetworkVariable<float>(0f);

    public NetworkVariable<float> InvincibleTime =
        new NetworkVariable<float>(0f);

    public NetworkVariable<bool> IsTyping =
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


        spriteRenderer.color = AssignedColour.Value;
        UpdatePlayerDisplay();
        UpdateAliveDisplay();
        ApplyFacingAngle(FacingAngle.Value);

        if (IsServer)
        {
            GameManager.instance.AssignSpawnData(this, out Vector3 targetPosition, out Color32 targetColor);

            transform.position = targetPosition;

            AssignedSpawn.Value = targetPosition;

            AssignedColour.Value = targetColor;
        }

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
    }


    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnNameChanged;
        Health.OnValueChanged -= OnIntValueChanged;
        Score.OnValueChanged -= OnIntValueChanged;
        AssignedColour.OnValueChanged -= OnColourChanged;
        FacingAngle.OnValueChanged -= OnFacingAngleChanged;
        IsAlive.OnValueChanged -= OnAliveChange;
    }

    private void OnNameChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnIntValueChanged(int previousValue, int newValue)
    {
        UpdatePlayerDisplay();
    }

    private void OnColourChanged(Color32 previousValue, Color32 newValue)
    {
        spriteRenderer.color = newValue;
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

    [Rpc(SendTo.Server)]
    private void SetPlayerNameRpc(FixedString64Bytes newName)
    {
        string value = newName.ToString().Trim();

        if (string.IsNullOrEmpty(value))
            value = $"Player {OwnerClientId}";

        if (value.Length > 16)
            value = value.Substring(0, 16);

        PlayerName.Value = new FixedString64Bytes(value);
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


    public void AddScore(int amount)
    {
        if (!IsServer)
            return;
        Score.Value += amount;
    }

    [Rpc(SendTo.Server)]
    public void SetFacingAngleRpc(float angle)
    {
        FacingAngle.Value = angle;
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
    }

}
