using System;
using Unity.Netcode;
using UnityEngine;

public class BriefVisual : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.2f;
    private float despawnTime;

    private Transform positionTransform = null;
    private Transform rotationTransform = null;

    private Vector3 positonOffset = Vector3.zero;
    private Vector3 rotationOffset = Vector3.zero;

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
            transform.position = positionTransform.position + positonOffset;
        }


        if(rotationTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationTransform.localRotation.eulerAngles + rotationOffset);
        }


        if (Time.time >= despawnTime)
        {
            Destroy(this.gameObject);
        }
    }

    public void SetTransformPositonPoint(Transform firePoint, Vector3 positonOffset)
    {
        this.positionTransform = firePoint;
        this.positonOffset = positonOffset;
    }

    public void SetTransformPositonPoint(Transform firePoint)
    {
        this.positionTransform = firePoint;
    }


    public void SetTransformRotationPoint(Transform firePoint, Vector3 rotationOffset)
    {
        this.positionTransform = firePoint;
        this.rotationOffset = rotationOffset;
    }



    public void SetTransformRotationPoint(Transform firePoint)
    {
        this.positionTransform = firePoint;
    }


    public void SetLifetime(float lifetime)
    {
        this.lifetime = lifetime;
    }
}
