using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Pool;

public class NetworkObjectPoolingManager : NetworkBehaviour
{
    public static NetworkObjectPoolingManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }


    [SerializeField] private GameObject pooledNetworkObjectsHolderPrefab;
    public static List<NetworkObjectPool> objectPools = new List<NetworkObjectPool>();
    private static GameObject pooledObjectsHolder;



    public override void OnNetworkSpawn()
    {
        objectPools = new List<NetworkObjectPool>();

        if (IsServer)
        {
            pooledObjectsHolder = Instantiate(pooledNetworkObjectsHolderPrefab);
            pooledObjectsHolder.GetComponent<NetworkObject>().Spawn();
        }
    }


    public GameObject InstantiatePooledNetworkObject(GameObject objectToSpawn, Vector3 spawnPosition, Quaternion spawnRotation)
    {
        if (!IsServer)
            return null;

        //search the available pools for a pool with the same name as the object
        NetworkObjectPool pool = objectPools.Find(p => p.ObjectPoolName == objectToSpawn.name);

        //if no existing pool for the object was found then create a new pool for that object and add that pool to the list of know pools
        if (pool == null)
        {
            pool = new NetworkObjectPool(objectToSpawn.name, pooledObjectsHolder, pooledNetworkObjectsHolderPrefab);

            objectPools.Add(pool);
        }

        //this is the object that will be spawned
        GameObject spawnedObject = null;

        //search the inactive gameobjects list for a game object to use as the new one
        foreach (GameObject obj in pool.inactiveObjects)
        {
            if (obj != null)
            {
                spawnedObject = obj;
                break;
            }
        }

        //if there is no inactive objects in the list we need to instansiate a new one
        if (spawnedObject == null)
        {
            //get holder parent object to organise in the hierarchy
            GameObject parentObject = objectPools.Find(p => p.ObjectPoolName == objectToSpawn.name).holder;

            spawnedObject = Instantiate(objectToSpawn, spawnPosition, spawnRotation);

            NetworkObject netObj = spawnedObject.GetComponent<NetworkObject>();

            netObj.Spawn(destroyWithScene: true);

            //if there is a parent object set spawned object to be its child
            if (parentObject != null)
            {
                StartCoroutine(SetNetworkObjectParent(netObj, parentObject));
            }

        }
        //we have a pooled object that we can respawn so we spawn it and remove it from the inactive list in that pool
        else
        {
            spawnedObject.transform.position = spawnPosition;
            spawnedObject.transform.rotation = spawnRotation;

            if (spawnedObject.TryGetComponent(out PooledNetworkObject pno))
            {
                pno.SetIsPooledState(false);

                Debug.Log("Unpooled");
            }

            pool.inactiveObjects.Remove(spawnedObject);


        }


        return spawnedObject;
    }


    public IEnumerator SetNetworkObjectParent(NetworkObject spawnedObject, GameObject parentObject)
    {
        if (!IsServer)
            yield break;


        if (!parentObject.TryGetComponent(out NetworkObject parentNo))
            yield break;


        while(!spawnedObject.IsSpawned || !parentNo.IsSpawned)
        {
            yield return null;
        }

        spawnedObject.TrySetParent(parentNo);
            
    }



    //returns an object to its respective pool
    public void ReturnNetworkObjectToPool(GameObject objectToPool)
    {
        if (!IsServer)
            return;

        //due to all pooled objects having (Clone) at the end we remove it 
        string poolName = objectToPool.name.Substring(0, objectToPool.name.Length - 7);

        //find the respective pool for that object
        NetworkObjectPool pool = objectPools.Find(p => p.ObjectPoolName == poolName);

        //if no pool was found then there is no pool for that object so we log a warning
        if (pool == null)
        {
            Debug.LogWarning("Trying to return a non pooled object (" + objectToPool.name + ")");
        }
        else
        //add it back to the pool
        {
            if(objectToPool.TryGetComponent(out PooledNetworkObject pno))
            {
                pno.SetIsPooledState(true);

                Debug.Log("Pooled");
            }

            pool.inactiveObjects.Add(objectToPool);
        }


    }

}


public class NetworkObjectPool
{
    //list of inactive objects
    public List<GameObject> inactiveObjects = new List<GameObject>();

    //name of the object pool (will be the same as the gameobject that is spawned)
    public string ObjectPoolName;

    public GameObject holder;

    public NetworkObjectPool(string poolName, GameObject poolsHolder, GameObject holderPrefab)
    {
        ObjectPoolName = poolName;

        if (NetworkManager.Singleton.IsServer)
        {
            holder = UnityEngine.Object.Instantiate(holderPrefab);
            holder.name = "Pooled " + poolName + "s";
            NetworkObject netObj = holder.GetComponent<NetworkObject>();
            netObj.Spawn();
            NetworkObjectPoolingManager.instance.StartCoroutine(NetworkObjectPoolingManager.instance.SetNetworkObjectParent(netObj, poolsHolder));
        }
    }

}



