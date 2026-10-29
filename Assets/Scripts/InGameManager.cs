using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;

public class InGameManager : NetworkBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform blueSpawn;
    [SerializeField] private Transform redSpawn;


    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            return;
        }

        NetworkManager.SceneManager.OnLoadEventCompleted += SpawnPlayers;
    }

    private void SpawnPlayers(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        foreach (ulong clientId in clientsCompleted)
        {
            Transform spawnPoint = blueSpawn;

            GameObject temp = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);

            NetworkObject netObj = temp.GetComponent<NetworkObject>();

            netObj.SpawnAsPlayerObject(clientId, destroyWithScene: true);
        }
    }


    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= SpawnPlayers;
        }
    }
}
