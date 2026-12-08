using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.Pool;

public class ObjectPoolingManager : NetworkBehaviour
{
    /*


    NOTE: THE BASE OBJECTPOOLINGMANAGER CLASS IS FROM MY IP2 GROUP PROJECT.
    THIS CODE WAS DONE BY ME IN IP2 SO IT IS MY OWN WORK
    IT JUST SAVES ME HAVING TO REDO IT FROM SCRATCH
    AND I KNOW IT WORKS. HOPEFULLY THIS IS OK, I WOULDVE ENDED
    UP WITH THE SAME SYSTEM REGARDLESS AND IVE STILL MODIFIED IT TO
    WORK WITH NETWORK GAME OBJECTS


    */
     


    //list of all the object pools
    public static List<ObjectPool> objectPools = new List<ObjectPool>();

    //these will be empty gameobjects in the scene so it doesn't get cluttered
    private static GameObject pooledObjectsHolder;


    private void Awake()
    {
        objectPools = new List<ObjectPool>();
        pooledObjectsHolder = new GameObject("Pooled Objects");
    }


    //instantiates an object into a pool
    public static GameObject InstantiatePooledObject(GameObject objectToSpawn, Vector3 spawnPosition, Quaternion spawnRotation,
        bool isNetworkObject = false, bool changeOwnerShip = false, ulong ownerClientId = NetworkManager.ServerClientId)
    {
        if (isNetworkObject && !NetworkManager.Singleton.IsServer)
        {
            Debug.Log($"Trying to spawn a network object when not server {objectToSpawn.name}");
            return null;
        }

        if (objectPools == null || objectToSpawn == null)
            return null;


        //search the available pools for a pool with the same name as the object
        ObjectPool pool = objectPools.Find(p => p.ObjectPoolName == objectToSpawn.name);

        //if no existing pool for the object was found then create a new pool for that object and add that pool to the list of know pools
        if (pool == null)
        {
            pool = new ObjectPool(objectToSpawn.name, pooledObjectsHolder);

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
            GameObject parentObject = pool.holder;

            if (parentObject == null)
                return null;

            spawnedObject = Instantiate(objectToSpawn, spawnPosition, spawnRotation);

            //if it is a network object spawn it in
            if(isNetworkObject)
            {
                if(spawnedObject.TryGetComponent(out NetworkObject netObj))
                {
                    netObj.Spawn(destroyWithScene: true);

                    if (changeOwnerShip)
                    {
                        netObj.ChangeOwnership(ownerClientId);
                    }
                }
            }

            //if there is a parent object set spawned object to be its child
            if (parentObject != null)
            {
                spawnedObject.transform.SetParent(parentObject.transform);
            }

        }
        //we have a pooled object that we can respawn so we spawn it and remove it from the inactive list in that pool
        else
        {
            spawnedObject.transform.position = spawnPosition;
            spawnedObject.transform.rotation = spawnRotation;

            if(isNetworkObject)
            {
                if (spawnedObject.TryGetComponent(out PooledNetworkObject pno))
                {
                    pno.SetIsPooledState(false);
                }

                if (spawnedObject.TryGetComponent(out NetworkTransform nt))
                {
                    nt.Teleport(spawnPosition, spawnRotation, objectToSpawn.transform.localScale);
                }

                if (changeOwnerShip)
                {
                    if (spawnedObject.TryGetComponent(out NetworkObject netObj))
                    {
                        netObj.ChangeOwnership(ownerClientId);
                    }
                    
                }

            }
            else
            {
                spawnedObject.SetActive(true);
            }

            pool.inactiveObjects.Remove(spawnedObject);
        }


        return spawnedObject;
    }



    //returns an object to its respective pool
    public static void ReturnObjectToPool(GameObject objectToPool, bool isNetworkObject = false)
    {

        if (isNetworkObject && !NetworkManager.Singleton.IsServer)
        {
            Debug.Log($"Trying to return a network object when not server {objectToPool.name}");
            return;
        }

        //due to all pooled objects having (Clone) at the end we remove it 
        string poolName = objectToPool.name.Substring(0, objectToPool.name.Length - 7);

        //find the respective pool for that object
        ObjectPool pool = objectPools.Find(p => p.ObjectPoolName == poolName);

        //typically we would log an error but because a client can join mid shooting we just make a new pool here
        if (pool == null)
        {
            pool = new ObjectPool(objectToPool.name, pooledObjectsHolder);

            objectPools.Add(pool);
        }
        else
        //add it back to the pool
        {
            if(isNetworkObject)
            {
                if (objectToPool.TryGetComponent(out PooledNetworkObject pno))
                {
                    pno.SetIsPooledState(true);
                }

                if (objectToPool.TryGetComponent(out NetworkObject no))
                {
                    no.RemoveOwnership();
                }
            }
            else
            {
                objectToPool.SetActive(false);
            }
            
            pool.inactiveObjects.Add(objectToPool);

            objectToPool.transform.position = new Vector3(1000, 1000, 1000);
        }


    }
}


public class ObjectPool
{
    //list of inactive objects
    public List<GameObject> inactiveObjects = new List<GameObject>();

    //name of the object pool (will be the same as the gameobject that is spawned)
    public string ObjectPoolName;

    public GameObject holder;

    public ObjectPool(string poolName, GameObject poolsHolder)
    {
        //if client manages to leave mid call try and prevent error
        if (poolsHolder == null)
            return;

        ObjectPoolName = poolName;
        holder = new GameObject("Pooled " + poolName + "s");  
        holder.transform.SetParent(poolsHolder.transform);
    }

}
