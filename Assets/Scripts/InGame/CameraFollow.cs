using System;
using Unity.Netcode;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3 (0, 0, -10f);
    [SerializeField] private float followSpeed = 8f;

    private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }


        Vector3 desiredPosition = target.position + offset;

        transform.position = desiredPosition;// Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);
    }


    public void SetTarget(Transform target)
    {
        this.target = target;
    }
}
