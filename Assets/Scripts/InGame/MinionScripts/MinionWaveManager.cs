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
    [SerializeField] private List<float> minionAttackRanges = new List<float>();
    [SerializeField] private float timeBetweenClosestEnemyChecks = 0.2f;
    private bool shouldSpawnWaves = false;

    private List<GameObject> minionTargetsForBlueTeam = new List<GameObject>();
    private List<GameObject> minionTargetsForRedTeam = new List<GameObject>();

    //minions only update the closest target every certain amount fo time we sue this variable to add a little delay between the minion checks
    //thsi will mean not very minion ends up checking the closest target at the same time every time check is done
    private float currentInitialDelayBetweenClosestCheck = 0.0f;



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
        //wait 1 second before spawning waves
        yield return new WaitForSeconds(1.0f);

        while (shouldSpawnWaves)
        {
            if(PauseManager.instance.GetPausedStatus())
            {
                yield return null;
            }
            SpawnMinionWave();
            //use this instead of normal wait for seconds since this means it will spawn wave during pause
            yield return WaitForNotPausedTime(timeBetweenWaves);
        }
    }


    private IEnumerator WaitForNotPausedTime(float duration)
    {
        float totalTime = 0f;
        while (totalTime < duration)
        {
            if (!PauseManager.instance.GetPausedStatus())
            {
                totalTime += Time.deltaTime;
            }
            yield return null;
        }
    }



    private void SpawnMinionWave()
    {
        if (!IsServer)
            return;

        //reset to 0 so the delay doesnt keep incrementing
        currentInitialDelayBetweenClosestCheck = 0.0f;

        for (int i = 0; i < blueMinionSpawns.Count; i++)
        {
            GameObject minion = ObjectPoolingManager.InstantiatePooledObject(minionPrefab, blueMinionSpawns[i].position, Quaternion.identity, true);

            NetworkMinion nm = minion.GetComponent<NetworkMinion>();

            nm.SetMinionTeam(Team.BLUE);
            nm.SetAttackRange(minionAttackRanges[i]);


            nm.StartDistanceCheckingForTarget(currentInitialDelayBetweenClosestCheck, timeBetweenClosestEnemyChecks);
            currentInitialDelayBetweenClosestCheck += timeBetweenClosestEnemyChecks / 4f;



            minionTargetsForRedTeam.Add(minion);
        }



        for(int i = 0; i < redMinionSpawns.Count; i++)
        {
            GameObject minion = ObjectPoolingManager.InstantiatePooledObject(minionPrefab, redMinionSpawns[i].position, Quaternion.identity, true);

            NetworkMinion nm = minion.GetComponent<NetworkMinion>();

            nm.SetMinionTeam(Team.RED);
            //reverse for red so its interesting
            nm.SetAttackRange(minionAttackRanges[3 - i]);

            currentInitialDelayBetweenClosestCheck -= timeBetweenClosestEnemyChecks / 4f;
            nm.StartDistanceCheckingForTarget(currentInitialDelayBetweenClosestCheck, timeBetweenClosestEnemyChecks);


            minionTargetsForBlueTeam.Add(minion);
        }


    }




    public void AddGameObjectToTargetList(Team team, GameObject obj)
    {
        if (!IsServer)
            return;

        if (team == Team.BLUE)
        {
            minionTargetsForRedTeam.Add(obj);
        }
        else if (team == Team.RED)
        {
            minionTargetsForBlueTeam.Add(obj);
        }
    }



    public Vector2 GetClosestObjectToMinion(Team minionTeam, Transform minion)
    {
        if (!IsServer)
            return Vector2.zero;


        if(minionTeam == Team.BLUE)
        {
            float closestDistance = float.MaxValue;
            Vector2 closestTarget = Vector2.zero;

            Vector2 minPos = (Vector2)minion.transform.position;

            for (int i = 0; i < minionTargetsForBlueTeam.Count; i++)
            {
                Vector2 objPos = (Vector2)minionTargetsForBlueTeam[i].transform.position;

                float distanceSqr = Vector2.SqrMagnitude(objPos - minPos);

                if (distanceSqr < closestDistance)
                {
                    closestTarget = objPos;
                    closestDistance = distanceSqr;
                }
            }


            return closestTarget;
        }
        else if(minionTeam == Team.RED)
        {
            float closestDistance = float.MaxValue;
            Vector2 closestTarget = Vector2.zero;

            Vector2 minPos = (Vector2)minion.transform.position;

            for (int i = 0; i < minionTargetsForRedTeam.Count; i++)
            {
                Vector2 objPos = (Vector2)minionTargetsForRedTeam[i].transform.position;

                float distanceSqr = Vector2.SqrMagnitude(objPos - minPos);

                if (distanceSqr < closestDistance)
                {
                    closestTarget = objPos;
                    closestDistance = distanceSqr;
                }
            }


            return closestTarget; 
        }


        return Vector2.zero;
    }





    public void RemoveObjectFromTargetList(Team objTeam, GameObject obj)
    {
        if (!IsServer)
            return;


        if(objTeam == Team.BLUE)
        {
            minionTargetsForRedTeam.Remove(obj);
        }
        else if(objTeam == Team.RED)
        {
            minionTargetsForBlueTeam.Remove(obj);
        }
    }
}
