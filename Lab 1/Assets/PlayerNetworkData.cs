using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine.SocialPlatforms.Impl;
public class PlayerNetworkData : NetworkBehaviour
{
    public NetworkVariable<FixedString64Bytes> PlayerName = new NetworkVariable<FixedString64Bytes>("Player");

    public NetworkVariable<int> Health = new NetworkVariable<int>(100);

    public NetworkVariable<int> Score = new NetworkVariable<int>(0);


    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
            return;

        NetworkGameManager gameManager =
            FindFirstObjectByType<NetworkGameManager>();

        string requestedName = gameManager.GetPlayerName();

        if (string.IsNullOrWhiteSpace(requestedName))
            requestedName = $"Player {OwnerClientId}";

        SetPlayerNameRpc(new FixedString64Bytes(requestedName));

        Debug.Log($"Spawned: {OwnerClientId} | Name: {PlayerName.Value} | Health: {Health.Value} | Score: {Score.Value}"); 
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

}
