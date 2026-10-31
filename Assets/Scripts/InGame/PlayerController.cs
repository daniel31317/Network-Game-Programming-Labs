using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;

    [SerializeField] private GameObject playerVisual;
    [SerializeField] private float aimAngleOffset = -90f;
    [SerializeField] private GameObject localPlayerMarker;

    private PlayerNetworkData networkData;
    private Vector2 aimInput;

    private PlayerControls controls;
    private Vector2 moveInput;

    private Camera mainCamera;

    private void Awake()
    {
        controls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        networkData = GetComponent<PlayerNetworkData>();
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
        NetworkManager.SceneManager.OnSceneEvent += OnSceneEventReceived;

        InitialiseCamera();
    }
    


    private void InitialiseCamera()
    {
        if (!IsOwner)
        {
            return;
        }

        if (localPlayerMarker != null)
            localPlayerMarker.SetActive(IsOwner);

        mainCamera = Camera.main;

        if (mainCamera)
        {
            CameraFollow cameraFollow = mainCamera.GetComponent<CameraFollow>();
            if (cameraFollow)
            {
                cameraFollow.SetTarget(transform);
            }
                   
        }       
    }

    private void OnSceneEventReceived(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType == SceneEventType.LoadComplete)
        {
            if (sceneEvent.ClientId == NetworkManager.Singleton.LocalClientId)
            {
                InitialiseCamera();
            }
        }
    }



    // Update is called once per frame
    void Update()
    {
        if (!IsOwner)
        {
            return;
        }


        if (!networkData.IsAlive.Value)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (networkData.IsTyping.Value)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = controls.Player.Move.ReadValue<Vector2>();

        aimInput = controls.Player.Aim.ReadValue<Vector2>();

        float distanceFromCamera = Mathf.Abs(Camera.main.transform.position.z - transform.position.z);

        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(aimInput.x, aimInput.y, distanceFromCamera));

        Vector2 direction = (Vector2)mouseWorld - (Vector2)transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + aimAngleOffset;

        playerVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        networkData.SetFacingAngleRpc(angle);

    }

    private void FixedUpdate()
    {
        if (!IsOwner) 
        { 
            return; 
        }

        if (!networkData.IsAlive.Value)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (networkData.IsTyping.Value)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
            


        float speed = moveSpeed;

        if(controls.Player.Sprint.IsPressed())
        {
            speed *= 2;
        }

        rb.linearVelocity = moveInput * speed;
    }




}
