using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerNetworkData : NetworkBehaviour
{
    private static readonly Vector3[] spawnLocations = new Vector3[]
    {
        new Vector3(-6, 0, 0),
        new Vector3(-2, 0, 0),
        new Vector3(2, 0, 0),
        new Vector3(6, 0, 0)
    };

    private static readonly Color32[] playerColours = new Color32[]
    {
        new Color32(255, 255, 255, 255), // White
        new Color32(255, 0, 0, 255),     // Red
        new Color32(0, 255, 0, 255),     // Green
        new Color32(0, 0, 255, 255)      // Blue
    };

    [SerializeField] private TMP_Text playerInfoText;

    public NetworkVariable<FixedString64Bytes> PlayerName =
        new NetworkVariable<FixedString64Bytes>("Player");

    public NetworkVariable<int> Health =
        new NetworkVariable<int>(100);

    public NetworkVariable<int> Score =
        new NetworkVariable<int>(0);

    public NetworkVariable<Color32> AssignedColour = 
        new NetworkVariable<Color32>(Color.white);


    [SerializeField] private GameObject playerBody;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = playerBody.GetComponent<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnNameChanged;
        Health.OnValueChanged += OnIntValueChanged;
        Score.OnValueChanged += OnIntValueChanged;
        AssignedColour.OnValueChanged += OnColourChanged;


        spriteRenderer.color = AssignedColour.Value;
        UpdatePlayerDisplay();

        if (IsServer)
        {
            int index = (int)OwnerClientId % playerColours.Length;

            transform.position = spawnLocations[index];
            AssignedColour.Value = playerColours[index];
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

    private void UpdatePlayerDisplay()
    {
        if (playerInfoText == null)
            return;

        playerInfoText.text =
            $"{PlayerName.Value}\n" +
            $"HP: {Health.Value}\n" +
            $"Score: {Score.Value}";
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

    [Rpc(SendTo.Server)]
    public void TakeDamageRpc(int damage)
    {
        Health.Value = Mathf.Max(Health.Value - damage, 0);
    }

    [Rpc(SendTo.Server)]
    public void AddScoreRpc(int amount)
    {
        Score.Value += amount;
    }


    private void Update()
    {
        // TEMPORARY LAB TEST CODE 
        if (!IsOwner)
            return;

        if (Keyboard.current.hKey.wasPressedThisFrame)
            TakeDamageRpc(10);

        if (Keyboard.current.pKey.wasPressedThisFrame)
            AddScoreRpc(1);
    }

}
