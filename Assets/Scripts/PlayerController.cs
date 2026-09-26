using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;

    [SerializeField] private GameObject playerBody;
    [SerializeField] private GameObject localPlayerMarker;

    private PlayerControls controls;
    private Vector2 moveInput;

    private Camera mainCamera;

    private void Awake()
    {
        controls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
    }


    private void OnEnable()
    {
        controls.Player.Enable();
        mainCamera = Camera.main;
    }


    private void OnDisable()
    {
        controls.Player.Disable();
    }


    private void Start()
    {

    }

    public override void OnNetworkSpawn()
    {
        if (localPlayerMarker != null)
            localPlayerMarker.SetActive(IsOwner);

        if(!IsOwner)
        { 
            return; 
        }

        CameraFollow cameraFollow = Camera.main.GetComponent<CameraFollow>();

        cameraFollow.SetTarget(transform);
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsOwner)
        {
            return;
        }

        moveInput = controls.Player.Move.ReadValue<Vector2>();


        Plane playerPlane = new Plane(Vector3.back, playerBody.transform.position);

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

 
        if (playerPlane.Raycast(ray, out float rayDistance))
        {
            Vector3 targetPosition = ray.GetPoint(rayDistance);
            Vector3 lookDirection = targetPosition - playerBody.transform.position;
            float angle = Mathf.Atan2(lookDirection.y, lookDirection.x) * Mathf.Rad2Deg;

            playerBody.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        }

    }

    private void FixedUpdate()
    {
        if (!IsOwner) 
        { 
            return; 
        }

        float speed = moveSpeed;

        if(controls.Player.Sprint.IsPressed())
        {
            speed *= 2;
        }

        Vector2 nextPos = rb.position + moveInput * speed * Time.fixedDeltaTime;

        rb.MovePosition(nextPos);
    }
}
