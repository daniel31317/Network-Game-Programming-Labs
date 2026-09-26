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

    [SerializeField] private NetworkList<Vector3> spawnLocations = new NetworkList<Vector3>();

    private void Awake()
    {
        
    }


    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnNameChanged;
        Health.OnValueChanged += OnIntValueChanged;
        Score.OnValueChanged += OnIntValueChanged;

        if(IsServer)
        {
            spawnLocations.Add(new Vector3(-6, 0, 0));
            spawnLocations.Add(new Vector3(-2, 0, 0));
            spawnLocations.Add(new Vector3(2, 0, 0));
            spawnLocations.Add(new Vector3(-6, 0, 0));
        }
        


        UpdatePlayerDisplay();


        transform.position = spawnLocations[0];
        RemoveSpawnLocationRpc();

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

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RemoveSpawnLocationRpc()
    {
        spawnLocations.RemoveAt(0);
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
