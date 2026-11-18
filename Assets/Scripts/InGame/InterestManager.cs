using NUnit.Framework;
using System;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEditor.PackageManager;
using UnityEngine;
using System.Linq;

public class InterestManager : NetworkBehaviour
{
    public static InterestManager instance;
    private Dictionary<ZoneIndex, List<NetworkObject>> interestZones = new Dictionary<ZoneIndex, List<NetworkObject>>(1000);
    private Dictionary<ulong, List<ZoneIndex>> playerActiveZones = new Dictionary<ulong, List<ZoneIndex>>(1000);

    private Vector2 zoneAroundPlayerSize = new Vector2(5, 5);
    private Vector2Int squaresToZoneEnd;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }

        squaresToZoneEnd = new Vector2Int((int)(zoneAroundPlayerSize.x - 1) / 2, (int)(zoneAroundPlayerSize.y - 1) / 2);
    }



    //returns if a network object is actually visible to a client (mainly used for NetworkObject.CheckObjectVisibility)
    public bool IsObjectVisibleToClient(NetworkObject networkObject, ulong clientId)
    {
        //if we are the server or the client owns it return that we should show
        if (clientId == NetworkManager.ServerClientId || clientId == networkObject.OwnerClientId)
            return true;

        ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(networkObject.transform.position);

        if (playerActiveZones.TryGetValue(clientId, out List<ZoneIndex> activeZones))
        {
            return activeZones.Contains(currentZone);
        }

        return false;
    }





    public void SetInitialNetworkObjectZone(NetworkObject networkObject, ZoneIndex initialZone)
    {
        //get if the current initial zone exists
        if (interestZones.TryGetValue(initialZone, out List<NetworkObject> netObjsInZone))
        {
            netObjsInZone.Add(networkObject);

            Debug.Log($"Added: {networkObject.name} to existing ZoneIndex {initialZone}");
        }
        //if not add it and reserve space
        else
        {
            interestZones[initialZone] = new List<NetworkObject>(100);
            interestZones[initialZone].Add(networkObject);

            Debug.Log($"Added: {networkObject.name} to new ZoneIndex {initialZone}");
        }

        //hide network objects from all clients initially
        foreach(ulong clientid in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (clientid == NetworkManager.ServerClientId || !networkObject.IsNetworkVisibleTo(clientid))
                continue;

            networkObject.NetworkHide(clientid);
        }
    }


    public void SetInitialPlayerNetworkObjectZone(NetworkObject networkObject, ulong clientId, ZoneIndex initialZone)
    {
        
        //same as above
        if (interestZones.TryGetValue(initialZone, out List<NetworkObject> netObjsInZone))
        {
            netObjsInZone.Add(networkObject);

            Debug.Log($"Added: {networkObject.name} to existing ZoneIndex {initialZone}");
        }
        else
        {
            interestZones[initialZone] = new List<NetworkObject>(100);
            interestZones[initialZone].Add(networkObject);

            Debug.Log($"Added: {networkObject.name} to new ZoneIndex {initialZone}");
        }


        //if we are server then return since we dont want to hide network objects on server
        if (clientId == NetworkManager.ServerClientId)
            return;


        //get zones around player
        playerActiveZones[clientId] = GetActiveZonesAroundPlayer(initialZone);

        //hide player from all other players except themselves
        foreach (ulong clientid in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (clientid == clientId || !networkObject.IsNetworkVisibleTo(clientid))
                continue;

            networkObject.NetworkHide(clientid);
        }


    }


    public void UpdateNetworkObjectZoneIndex(NetworkObject networkObject, ZoneIndex oldZone, ZoneIndex newZone)
    {
        //remnove object from old zone
        if(interestZones.TryGetValue(oldZone, out List<NetworkObject> netObjsInOldZone))
        {
            //https://www.vertexfragment.com/ramblings/list-removal-performance/
            int lastIndex = netObjsInOldZone.Count - 1;
            int index = netObjsInOldZone.IndexOf(networkObject);
            //duplicate the last object to the current object (overwriting it) and then remove it
            netObjsInOldZone[index] = netObjsInOldZone[lastIndex];
            netObjsInOldZone.RemoveAt(lastIndex);
        }


        //add to new zone
        if (interestZones.TryGetValue(newZone, out List<NetworkObject> netObjsInNewZone))
        {
            netObjsInNewZone.Add(networkObject);
        }
        else
        {
            interestZones[newZone] = new List<NetworkObject>(100);
            interestZones[newZone].Add(networkObject);
        }
    }



    public void UpdatePlayerNetworkObjectZoneIndex(NetworkObject networkObject, ulong clientId, ZoneIndex oldZone, ZoneIndex newZone)
    {
        //remnove object from old zone
        if (interestZones.TryGetValue(oldZone, out List<NetworkObject> netObjsInOldZone))
        {
            //https://www.vertexfragment.com/ramblings/list-removal-performance/
            int lastIndex = netObjsInOldZone.Count - 1;
            int index = netObjsInOldZone.IndexOf(networkObject);
            //duplicate the last object to the current object (overwriting it) and then remove it
            netObjsInOldZone[index] = netObjsInOldZone[lastIndex];
            netObjsInOldZone.RemoveAt(lastIndex);
        }


        //add to new zone
        if (interestZones.TryGetValue(newZone, out List<NetworkObject> netObjsInNewZone))
        {
            netObjsInNewZone.Add(networkObject);
        }
        else
        {
            interestZones[newZone] = new List<NetworkObject>(100);
            interestZones[newZone].Add(networkObject);
        }


        //we dont want to hide any network objects on the server client
        if (clientId == NetworkManager.ServerClientId)
            return;

        if (playerActiveZones.TryGetValue(clientId, out List<ZoneIndex> currentActiveZones))
        {
            List<ZoneIndex> newActiveZones = GetActiveZonesAroundPlayer(newZone);

            playerActiveZones[clientId] = newActiveZones;

            //https://stackoverflow.com/questions/12795882/quickest-way-to-compare-two-generic-lists-for-differences

            //this like the question will return items that show up ion the first list but not the second meaning they should be hidden
            List<ZoneIndex> hideTheseZones = currentActiveZones.Except(newActiveZones).ToList();
            //this again like the question but its zone indexes that are new and not in the previous one
            List<ZoneIndex> showTheseZones = newActiveZones.Except(currentActiveZones).ToList();


            

            for (int i = 0; i < hideTheseZones.Count; i++)
            {
                HideZoneToClient(hideTheseZones[i], clientId);
            }

            for (int i = 0; i < showTheseZones.Count; i++)
            {
                ShowZoneToClient(showTheseZones[i], clientId);
            }
            
        }
    }



    public List<ZoneIndex> GetActiveZonesAroundPlayer(ZoneIndex initialZone)
    {
        List<ZoneIndex> newActiveZones = new List<ZoneIndex>((int)(zoneAroundPlayerSize.x * zoneAroundPlayerSize.y));
        newActiveZones.Add(initialZone);


        //loop thorugh all sqaures around player
        for (int i = -squaresToZoneEnd.x; i <= squaresToZoneEnd.x; i++)
        {
            for (int j = -squaresToZoneEnd.y; j <= squaresToZoneEnd.y; j++)
            {
                //skip client sqaure
                if (i == 0 && j == 0)
                    continue;

                ZoneIndex newZone = new ZoneIndex(i + initialZone.x, j + initialZone.y);

                //if zone doesnt exists initialise it
                if (!interestZones.TryGetValue(newZone, out List<NetworkObject> objList))
                {
                    interestZones[newZone] = new List<NetworkObject>(100);
                    Debug.Log($"Create new ZoneIndex {newZone}");
                }

                newActiveZones.Add(newZone);
            }
        }

        return newActiveZones;
    }



    private void HideZoneToClient(ZoneIndex index, ulong clientId)
    {
        if (interestZones.TryGetValue(index, out List<NetworkObject> hideTheseObjects))
        {
            for(int i = 0; i < hideTheseObjects.Count; i++)
            {
                if (hideTheseObjects[i].IsNetworkVisibleTo(clientId) && hideTheseObjects[i].OwnerClientId != clientId)
                {
                    hideTheseObjects[i].NetworkHide(clientId);
                }
            }
        }
    }


    private void ShowZoneToClient(ZoneIndex index, ulong clientId)
    {
        if (interestZones.TryGetValue(index, out List<NetworkObject> showTheseObjects))
        {
            for(int i = 0; i < showTheseObjects.Count; i++)
            {
                if (!showTheseObjects[i].IsNetworkVisibleTo(clientId))
                {
                    showTheseObjects[i].NetworkShow(clientId);
                }
            }
        }
    }



}


public struct ZoneIndex : IEquatable<ZoneIndex>
{
    public ZoneIndex(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public int x;
    public int y;
    public const float zoneSize = 5.0f;

    public static ZoneIndex WorldPosToZoneIndex(Vector3 worldPosition)
    {
        return new ZoneIndex(Mathf.FloorToInt(worldPosition.x / zoneSize), Mathf.FloorToInt(worldPosition.y / zoneSize));
    }

    public bool Equals(ZoneIndex other)
    {
        return other.x == x && other.y == y;
    }

    //https://stackoverflow.com/questions/371328/why-is-it-important-to-override-gethashcode-when-equals-method-is-overridden
    public override int GetHashCode()
    {
        return HashCode.Combine(x, y);
    }


    //https://stackoverflow.com/questions/25461585/operator-overloading-equals?__cf_chl_tk=eVGpnmj9k_gOmB89F3TltIFkiMQpBTlM3JzLXcThU4s-1794977475-1.0.1.1-l4Ts079joKggEToDjVLjWPosh3eOD5gWqoHaC2Z.gJA
    public static bool operator ==(ZoneIndex zone1, ZoneIndex zone2)
    {
        return zone1.x == zone2.x && zone1.y == zone2.y;
    }


    public static bool operator !=(ZoneIndex zone1, ZoneIndex zone2)
    {
        return zone1.x != zone2.x || zone1.y != zone2.y;
    }


    //https://stackoverflow.com/questions/25461585/operator-overloading-equals?__cf_chl_tk=eVGpnmj9k_gOmB89F3TltIFkiMQpBTlM3JzLXcThU4s-1794977475-1.0.1.1-l4Ts079joKggEToDjVLjWPosh3eOD5gWqoHaC2Z.gJA#:~:text=obj%20is%20Box%20%26%26%20%20Equals(obj%20as%20Box)%3B
    public override bool Equals(object obj)
    {
        return obj is ZoneIndex other && Equals(other);
    }


    //for debug.log
    public override string ToString()
    {
        return $"({x}, {y})";
    }
}
