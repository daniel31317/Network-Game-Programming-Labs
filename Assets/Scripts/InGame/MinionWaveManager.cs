using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using static Definitions;


public class MinionWaveManager : NetworkBehaviour
{
    public static MinionWaveManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }


    [Header("Minion")]
    [SerializeField] private GameObject minionPrefab;
    [SerializeField] private List<Transform> blueMinionSpawns;
    [SerializeField] private List<Transform> redMinionSpawns;
    [Header("Wave Settings")]
    [SerializeField] private float timeBetweenWaves = 30.0f;
    private bool shouldSpawnWaves = false;



    public override void OnNetworkSpawn()
    {
        
    }

    public void StartSpawningWaves()
    {
        if (!IsServer)
            return;

        shouldSpawnWaves = true;

        StartCoroutine(SpawnWaves());
    }


    private IEnumerator SpawnWaves()
    {
        while(shouldSpawnWaves)
        {
            SpawnMinionWave();
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }



    private void SpawnMinionWave()
    {
        if (!IsServer)
            return;

        for(int i = 0; i < blueMinionSpawns.Count; i++)
        {
            GameObject minion = Instantiate(minionPrefab, blueMinionSpawns[i].position, Quaternion.identity);

            NetworkObject netObj = minion.GetComponent<NetworkObject>();

            netObj.Spawn(destroyWithScene: true);

            minion.GetComponent<NetworkMinion>().SetMinionTeam(Team.BLUE);
        }



        for(int i = 0; i < redMinionSpawns.Count; i++)
        {
            GameObject minion = Instantiate(minionPrefab, redMinionSpawns[i].position, Quaternion.identity);

            NetworkObject netObj = minion.GetComponent<NetworkObject>();

            netObj.Spawn(destroyWithScene: true);

            minion.GetComponent<NetworkMinion>().SetMinionTeam(Team.RED);
        }


    }


}
