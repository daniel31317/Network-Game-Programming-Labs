using System;
using Unity.Netcode;
using UnityEngine;

public class NetworkMuzzleFlash : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.2f;
    private float despawnTime;

    private Transform firePoint;

    private void Start()
    {
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        transform.position = firePoint.position;

        if (Time.time >= despawnTime)
        {
            Destroy(this.gameObject);
        }
    }

    public void SetFirePoint(Transform firePoint)
    {
        this.firePoint = firePoint;
    }
}
