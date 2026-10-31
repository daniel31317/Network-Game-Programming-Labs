using System;
using Unity.Netcode;
using UnityEngine;

public class BreifVisual : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.2f;
    private float despawnTime;

    private Transform positionTransform = null;
    private Transform rotationTransform = null;

    private void Start()
    {
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        //check for bullets being shot whilst disconnecting or the firepoint not existing
        if (!positionTransform)
        {
            Destroy(this.gameObject);
            return;
        }

        if(positionTransform != null)
        {
            transform.position = positionTransform.position;
        }


        if(rotationTransform != null)
        {
            transform.rotation = rotationTransform.localRotation;
        }


        if (Time.time >= despawnTime)
        {
            Destroy(this.gameObject);
        }
    }

    public void SetTransformPositonPoint(Transform firePoint)
    {
        this.positionTransform = firePoint;
    }


    public void SetTransformRotationPoint(Transform firePoint)
    {
        this.positionTransform = firePoint;
    }
}
