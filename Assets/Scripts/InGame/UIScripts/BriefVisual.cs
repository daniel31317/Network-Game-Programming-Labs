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

    private bool shouldDestroy = true;

    private void Start()
    {
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {

        if(positionTransform != null && rotationTransform != null)
        {
            transform.position = positionTransform.position + (rotationTransform.up * positonOffset.y);         
        }


        if(rotationTransform != null)
        {
            transform.rotation = Quaternion.Euler(rotationTransform.localRotation.eulerAngles + rotationOffset);
        }


        if (Time.time >= despawnTime && shouldDestroy)
        {
            Destroy(this.gameObject);
        }
    }

    public void SetTransformPositonPoint(Transform positionTransform, Vector3 positonOffset)
    {
        this.positionTransform = positionTransform;
        this.positonOffset = positonOffset;
    }

    public void SetTransformPositonPoint(Transform positionTransform)
    {
        this.positionTransform = positionTransform;
    }


    public void SetTransformRotationPoint(Transform rotationTransform, Vector3 rotationOffset)
    {
        this.rotationTransform = rotationTransform;
        this.rotationOffset = rotationOffset;
    }



    public void SetTransformRotationPoint(Transform rotationTransform)
    {
        this.rotationTransform = rotationTransform;
    }


    public void SetLifetime(float lifetime)
    {
        this.lifetime = lifetime;
    }

    public void UpdateAbilityLifetime(float newLifetime)
    {
        despawnTime = Time.time + newLifetime;
    }


    public void StopAutomaticDestroy()
    {
        shouldDestroy = false;
    }

    public void AllowAutoDestroy()
    {
        shouldDestroy = true;
    }
}
