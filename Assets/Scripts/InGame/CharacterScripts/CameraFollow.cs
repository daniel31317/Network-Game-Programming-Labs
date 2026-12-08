using System;
using Unity.Netcode;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3 (0, 0, -10f);
    private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }


        Vector3 desiredPosition = target.position + offset;

        transform.position = desiredPosition;
    }


    public void SetTarget(Transform target)
    {
        this.target = target;
    }
} 
