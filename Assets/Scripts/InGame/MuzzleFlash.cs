using System;
using Unity.Netcode;
using UnityEngine;

public class MuzzleFlash : MonoBehaviour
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
        //check for bullets being shot whilst disconnecting or the firepoint not existing
        if (!firePoint)
        {
            Destroy(this.gameObject);
            return;
        }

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
