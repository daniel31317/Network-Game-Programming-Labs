using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using System.Linq;

public class InterestManager : NetworkBehaviour
{
    public static InterestManager instance;
    private Dictionary<ZoneIndex, List<NetworkObject>> interestZones = new Dictionary<ZoneIndex, List<NetworkObject>>(1000);
    private Dictionary<ulong, List<ZoneIndex>> playerActiveZones = new Dictionary<ulong, List<ZoneIndex>>(1000);

    private Vector2Int zoneAroundPlayerSize = new Vector2Int(5, 5);

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }

    }
     


    //returns if a network object is actually visible to a client (mainly used for NetworkObject.CheckObjectVisibility)
    public bool IsObjectVisibleToClient(NetworkObject networkObject, ulong clientId)
    {
        //if we are the server or the client owns it return that we should show
        if (clientId == NetworkManager.ServerClientId || clientId == networkObject.OwnerClientId)
            return true;

        ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(networkObject.transform.position);

        //spectator if not found
        if (!playerActiveZones.TryGetValue(clientId, out List<ZoneIndex> activeZones))
        {
            return true;       
        }

        //return wether or not the current zone of the network object is within a players activezones
        return activeZones.Contains(currentZone);
    }


    public bool IsObjectVisibleToClientWithExtraRange(NetworkObject networkObject, ulong clientId, Vector2Int zoneSize)
    {
        //if we are the server or the client owns it return that we should show
        if (clientId == NetworkManager.ServerClientId || clientId == networkObject.OwnerClientId)
            return true;

        List<ZoneIndex> currentZones = GetZonesInAreaFromCentre(ZoneIndex.WorldPosToZoneIndex(networkObject.transform.position), zoneSize);


        //must be spectator
        if (!playerActiveZones.TryGetValue(clientId, out List<ZoneIndex> activeZones))
        {
            return true;
        }


        ZoneIndex closestZone = GetClosestZoneToOtherZone(currentZones, activeZones[0]);
        return activeZones.Contains(closestZone);
    }




    public void SetInitialNetworkObjectZone(NetworkObject networkObject, ZoneIndex initialZone)
    {
        if (!IsServer)
            return;

        //get if the current initial zone exists and if not make a new list
        if (!interestZones.TryGetValue(initialZone, out List<NetworkObject> netObjsInZone))
        {
            interestZones[initialZone] = new List<NetworkObject>(100);
        }

        interestZones[initialZone].Add(networkObject);
    }




    public void SetInitialNetworkObjectWithExtraRangeZone(NetworkObject networkObject, ZoneIndex initialZone, Vector2Int zoneSize)
    {
        if (!IsServer)
            return;

        List<ZoneIndex> zonesInitiallyIn = GetZonesInAreaFromCentre(initialZone, zoneSize);

        for(int i = 0; i < zonesInitiallyIn.Count; i++)
        {
            //get if the current initial zone exists and if not make a new list
            if (!interestZones.TryGetValue(zonesInitiallyIn[i], out List<NetworkObject> netObjsInZone))
            {
                interestZones[zonesInitiallyIn[i]] = new List<NetworkObject>(100);
            }

            interestZones[zonesInitiallyIn[i]].Add(networkObject);
        }
    }


    public void SetInitialPlayerNetworkObjectZone(NetworkObject networkObject, ulong clientId, ZoneIndex initialZone)
    {
        if (!IsServer)
            return;

        //same as above
        if (!interestZones.TryGetValue(initialZone, out List<NetworkObject> netObjsInZone))
        {
            interestZones[initialZone] = new List<NetworkObject>(100);
        }

        interestZones[initialZone].Add(networkObject);


        //if we are server then return since we dont want to hide network objects on server
        if (clientId == NetworkManager.ServerClientId)
            return;

        //get zones around player
        playerActiveZones[clientId] = GetZonesInAreaFromCentre(initialZone, zoneAroundPlayerSize);
    }


    public void UpdateNetworkObjectZoneIndex(NetworkObject networkObject, ZoneIndex oldZone, ZoneIndex newZone)
    {
        if (!IsServer)
            return;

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
        if (!interestZones.TryGetValue(newZone, out List<NetworkObject> netObjsInNewZone))
        {
            interestZones[newZone] = new List<NetworkObject>(100);
        }

        interestZones[newZone].Add(networkObject);

        foreach (ulong clientid in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (clientid == NetworkManager.ServerClientId)
                continue;

            //must be spectator
            if (!playerActiveZones.TryGetValue(clientid, out List<ZoneIndex> activeZones))
            {
                if (!networkObject.IsNetworkVisibleTo(clientid))
                {
                    networkObject.NetworkShow(clientid);
                }
                continue;
            }


            bool canSeeOBjectZone = playerActiveZones[clientid].Contains(newZone);
            bool isObjectVisible = networkObject.IsNetworkVisibleTo(clientid);

            //if the new zone is within a players active zones 
            if (canSeeOBjectZone && !isObjectVisible)
            {
                networkObject.NetworkShow(clientid);
            }
            else if(!canSeeOBjectZone && isObjectVisible && networkObject.OwnerClientId != clientid)
            {
                networkObject.NetworkHide(clientid);
            }
        }

    }


    public void UpdateNetworkObjectZoneIndexWithExtraRange(NetworkObject networkObject, ZoneIndex oldZone, ZoneIndex newZone, Vector2Int zoneSize)
    {
        if (!IsServer)
            return;


        List<ZoneIndex> oldZones = GetZonesInAreaFromCentre(oldZone, zoneSize);
        List<ZoneIndex> newZones = GetZonesInAreaFromCentre(newZone, zoneSize);

        //https://stackoverflow.com/questions/12795882/quickest-way-to-compare-two-generic-lists-for-differences

        //this like the question will return items that show up ion the first list but not the second meaning they should be removed
        List<ZoneIndex> removeTheseZones = oldZones.Except(newZones).ToList();
        //this again like the question but its zone indexes that are new and not in the previous one
        List<ZoneIndex> addTheseZones = newZones.Except(oldZones).ToList();



        for(int i = 0; i < removeTheseZones.Count; i++)
        {
            //remnove object from old zone
            if (interestZones.TryGetValue(removeTheseZones[i], out List<NetworkObject> netObjsInOldZone))
            {
                //https://www.vertexfragment.com/ramblings/list-removal-performance/
                int lastIndex = netObjsInOldZone.Count - 1;
                int index = netObjsInOldZone.IndexOf(networkObject);
                //duplicate the last object to the current object (overwriting it) and then remove it
                netObjsInOldZone[index] = netObjsInOldZone[lastIndex];
                netObjsInOldZone.RemoveAt(lastIndex);
            }
        }


        for (int i = 0; i < addTheseZones.Count; i++)
        {
            //add to new zone
            if (!interestZones.TryGetValue(addTheseZones[i], out List<NetworkObject> netObjsInNewZone))
            {
                interestZones[addTheseZones[i]] = new List<NetworkObject>(100);
            }

            interestZones[addTheseZones[i]].Add(networkObject);
        }


        foreach (ulong clientid in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (clientid == NetworkManager.ServerClientId)
                continue;

            //must be spectator
            if (!playerActiveZones.TryGetValue(clientid, out List<ZoneIndex> activeZones))
            {
                if (!networkObject.IsNetworkVisibleTo(clientid))
                {
                    networkObject.NetworkShow(clientid);
                }
                continue;
            }



            //since the centre of active zones is added to it first it is the players active zone
            ZoneIndex closestZoneToPlayer = GetClosestZoneToOtherZone(newZones, activeZones[0]);
            bool canSeeOBjectZone = playerActiveZones[clientid].Contains(closestZoneToPlayer);
            bool isObjectVisible = networkObject.IsNetworkVisibleTo(clientid);

            //if the new zone is within a players active zones 
            if (canSeeOBjectZone && !isObjectVisible)
            {
                networkObject.NetworkShow(clientid);
            }
            else if (!canSeeOBjectZone && isObjectVisible && networkObject.OwnerClientId != clientid)
            {
                networkObject.NetworkHide(clientid);
            }
        }

    }



    public void UpdatePlayerNetworkObjectZoneIndex(NetworkObject networkObject, ulong clientId, ZoneIndex oldZone, ZoneIndex newZone)
    {
        if (!IsServer || oldZone == newZone)
            return;

        //remnove object from old zone
        if (interestZones.TryGetValue(oldZone, out List<NetworkObject> netObjsInOldZone))
        {
            //https://www.vertexfragment.com/ramblings/list-removal-performance/
            int lastIndex = netObjsInOldZone.Count - 1;
            int index = netObjsInOldZone.IndexOf(networkObject);
            //duplicate the last object to the current object (overwriting it) and then remove it
            if(index >= 0 && index <= lastIndex)
            {
                netObjsInOldZone[index] = netObjsInOldZone[lastIndex];
                netObjsInOldZone.RemoveAt(lastIndex);
            }
        }


        //add to new zone
        if (!interestZones.TryGetValue(newZone, out List<NetworkObject> netObjsInNewZone))
        {
            interestZones[newZone] = new List<NetworkObject>(100);
        }

        if (!interestZones[newZone].Contains(networkObject))
        {
            interestZones[newZone].Add(networkObject);
        }


        //show moving player to clients
        foreach (ulong clientid in NetworkManager.Singleton.ConnectedClientsIds)
        {
            if (clientid == NetworkManager.ServerClientId)
                continue;

            //must be spectator
            if (!playerActiveZones.TryGetValue(clientid, out List<ZoneIndex> activeZones))
            {
                if (!networkObject.IsNetworkVisibleTo(clientid))
                {
                    networkObject.NetworkShow(clientid);
                }
                continue;
            }


            bool canSeeOBjectZone = playerActiveZones[clientid].Contains(newZone);
            bool isObjectVisible = networkObject.IsNetworkVisibleTo(clientid);

            //if the new zone is within a players active zones 
            if (canSeeOBjectZone && !isObjectVisible)
            {
                networkObject.NetworkShow(clientid);
            }
            else if (!canSeeOBjectZone && isObjectVisible && networkObject.OwnerClientId != clientid)
            {
                networkObject.NetworkHide(clientid);
            }
        }




        //we dont want to hide any network objects on the server client
        if (clientId == NetworkManager.ServerClientId)
            return;

        if (playerActiveZones.TryGetValue(clientId, out List<ZoneIndex> currentActiveZones))
        {
            List<ZoneIndex> newActiveZones = GetZonesInAreaFromCentre(newZone, zoneAroundPlayerSize);

            playerActiveZones[clientId] = newActiveZones;

            //https://stackoverflow.com/questions/12795882/quickest-way-to-compare-two-generic-lists-for-differences

            //this like the question will return items that show up ion the first list but not the second meaning they should be hidden
            List<ZoneIndex> hideTheseZones = currentActiveZones.Except(newActiveZones).ToList();


            //this again like the question but its zone indexes that are new and not in the previous one
            //List<ZoneIndex> showTheseZones = newActiveZones.Except(currentActiveZones).ToList();


            

            for (int i = 0; i < hideTheseZones.Count; i++)
            {
                HideZoneToClient(hideTheseZones[i], clientId);
            }


            //not the most optimal thing i know but it was a simple solution
            //to keeping bigger objects that require more than one zone
            //still visible on the client when they were moving away
            //from another player using it
            //i think its better to do this than instead searching every single 
            //active zone and checking for duplicates in hidethese zones 
            //there probably is a better solution but it is only an increase from
            //5 zones being shown to 25 also it does mean any potential other bugs
            //from things being not shown correctly might be fixed here 
            for (int i = 0; i < newActiveZones.Count; i++)
            {
                ShowZoneToClient(newActiveZones[i], clientId);
            }
            
        }
    }

    public ZoneIndex GetClosestZoneToOtherZone(List<ZoneIndex> zonesToLookAt, ZoneIndex otherZone)
    {
        if (!IsServer)
            return otherZone;

        ZoneIndex closestZone = new ZoneIndex(int.MaxValue, int.MaxValue);
        int closestDistance = int.MaxValue;

        for(int i = 0; i < zonesToLookAt.Count; i++)
        {
            int distance = otherZone.GetMaxAxisDistanceToZone(zonesToLookAt[i]);

            if(distance < closestDistance)
            {
                closestDistance = distance;
                closestZone = zonesToLookAt[i];
            }
        }


        return closestZone;

    }

    public List<ZoneIndex> GetZonesInAreaFromCentre(ZoneIndex centreZone, Vector2Int zoneSize)
    {
        if (!IsServer)
            return new List<ZoneIndex>();

        List<ZoneIndex> newActiveZones = new List<ZoneIndex>((int)(zoneSize.x * zoneSize.y));
        newActiveZones.Add(centreZone);

        Vector2Int squaresToZoneEnd = new Vector2Int((int)(zoneSize.x - 1) / 2, (int)(zoneSize.y - 1) / 2);


        //loop thorugh all sqaures around player
        for (int i = -squaresToZoneEnd.x; i <= squaresToZoneEnd.x; i++)
        {
            for (int j = -squaresToZoneEnd.y; j <= squaresToZoneEnd.y; j++)
            {
                //skip client sqaure
                if (i == 0 && j == 0)
                    continue;

                ZoneIndex newZone = new ZoneIndex(i + centreZone.x, j + centreZone.y);

                //if zone doesnt exists initialise it
                if (!interestZones.TryGetValue(newZone, out List<NetworkObject> objList))
                {
                    interestZones[newZone] = new List<NetworkObject>(100);
                }

                newActiveZones.Add(newZone);
            }
        }

        return newActiveZones;
    }


    public void MakePLayerSeeWholeMap(ulong clientId, bool showMap)
    {
        if (!IsServer || clientId == NetworkManager.ServerClientId)
            return;

        if (showMap)
        {
            playerActiveZones.Remove(clientId);

            //show all zones
            foreach (var zone in interestZones)
            {
                List<NetworkObject> NetObjs = zone.Value;
                for (int i = 0; i < NetObjs.Count; i++)
                {
                    if (NetObjs[i] != null && !NetObjs[i].IsNetworkVisibleTo(clientId))
                    {
                        NetObjs[i].NetworkShow(clientId);
                    }
                }
            }
        }
        else
        {
            //if client still exist
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client) && client.PlayerObject != null)
            {
                ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(client.PlayerObject.transform.position);
                List<ZoneIndex> newActiveZones = GetZonesInAreaFromCentre(currentZone, zoneAroundPlayerSize);
                playerActiveZones[clientId] = newActiveZones;

                //hide all zones again
                foreach (var zone in interestZones)
                {
                    if (newActiveZones.Contains(zone.Key))
                        continue;

                    HideZoneToClient(zone.Key, clientId);
                }

                //show active zones
                for (int i = 0; i < newActiveZones.Count; i++)
                {
                    ShowZoneToClient(newActiveZones[i], clientId);
                }
            }
        }
    }



    private void HideZoneToClient(ZoneIndex index, ulong clientId)
    {
        if (interestZones.TryGetValue(index, out List<NetworkObject> hideTheseObjects))
        {
            for(int i = 0; i < hideTheseObjects.Count; i++)
            {
                if (hideTheseObjects[i] == null)
                    continue;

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
                if (showTheseObjects[i] == null)
                    continue;

                if (!showTheseObjects[i].IsNetworkVisibleTo(clientId))
                {
                    showTheseObjects[i].NetworkShow(clientId);
                }     
            }
        }
    }


    public void HandlePlayerReconnecting(ulong oldClientId, ulong newClientId)
    {
        if (!IsServer)
            return;

        //swap active zones to new client id and remove the old one from the dictionary
        playerActiveZones[newClientId] = playerActiveZones[oldClientId];

        playerActiveZones.Remove(oldClientId);
    }


    public void ShowTowerToSpectators(NetworkTower[] towers, ulong clientId)
    {
        if (!IsServer)
            return;


        for(int i = 0; i < towers.Length; i++)
        {
            if (!towers[i].NetworkObject.IsNetworkVisibleTo(clientId))
            {
                towers[i].NetworkObject.NetworkShow(clientId);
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
    public const float zoneSize = 5.5f;

    public static ZoneIndex WorldPosToZoneIndex(Vector3 worldPosition)
    {
        return new ZoneIndex(Mathf.FloorToInt(worldPosition.x / zoneSize), Mathf.FloorToInt(worldPosition.y / zoneSize));
    }

    public Vector2Int GetDistanceToZone(ZoneIndex zonePosition)
    {
        return new Vector2Int(Mathf.Abs(zonePosition.x - x), Mathf.Abs(zonePosition.y - y));
    }


    public int GetMaxAxisDistanceToZone(ZoneIndex zonePosition)
    {
        Vector2Int distanceToZone = GetDistanceToZone(zonePosition);
        return Math.Max(distanceToZone.x, distanceToZone.y);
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
