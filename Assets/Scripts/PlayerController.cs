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

    private void Awake()
    {
        controls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
    }


    private void OnEnable()
    {
        controls.Player.Enable();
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


        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();

        if (moveInput.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(moveInput.y, moveInput.x)
            * Mathf.Rad2Deg;

            angle -= 90;

            playerBody.transform.rotation = Quaternion.Euler(0f, 0f, angle);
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
