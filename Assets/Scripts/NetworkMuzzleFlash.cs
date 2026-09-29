using System;
using Unity.Netcode;
using UnityEngine;

public class NetworkMuzzleFlash : NetworkBehaviour
{
    [SerializeField] private float lifetime = 0.2f;
    private float despawnTime;

    private Transform firePoint;

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        if (!IsServer)
            return;

        transform.position = firePoint.position;

        if (Time.time >= despawnTime)
        {
            NetworkObject.Despawn();
        }
    }

    public void SetFirePoint(Transform firePoint)
    {
        this.firePoint = firePoint;
    }
}
