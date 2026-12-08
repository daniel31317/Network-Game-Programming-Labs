using NUnit.Framework;
using System.Collections.Generic;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;

public class Spectator : MonoBehaviour
{
    private SpectatorControls controls;
    private Camera cam;
    [SerializeField] private float camMoveSpeed = 0.1f;

    private List<GameObject> playerObjects = new List<GameObject>();

    private bool freeCam = true;
    private int targetIndex = 0;

    public bool IsTyping = false;
    private GameObject escMenuUi;
    private GameObject scorebaordUI;



    private void Awake()
    {
        controls = new SpectatorControls();

        UiProperties ui = FindFirstObjectByType<UiProperties>();
        if (ui != null)
        {
            escMenuUi = ui.escMenuUI;
            escMenuUi.SetActive(false);
            scorebaordUI = ui.scoreboardUI;
            scorebaordUI.SetActive(false);
        }
    }

    private void Start()
    {
        cam = Camera.main;

        NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        for(int i = 0; i < players.Length; i++)
        {
            playerObjects.Add(players[i].gameObject);
        }
    }

    private void OnEnable()
    {
        controls.Spectator.Enable();
    }

    private void OnDisable()
    {
        controls.Spectator.Disable();
    }

    private void Update()
    {
        HandleScoreBoardInput();
        HandleSettingsInput();

        if (escMenuUi.activeSelf)
            return;


        if (!IsTyping && controls.Spectator.ToggleFreeCamera.WasPressedThisFrame())
        {
            freeCam = !freeCam;
        }


        if (freeCam)
        {
            //move player unless typing
            if (!IsTyping)
            {
                Vector2 moveInput = controls.Spectator.Move.ReadValue<Vector2>();
                cam.transform.position += new Vector3(moveInput.x * camMoveSpeed, moveInput.y * camMoveSpeed, 0);
            }
        }
        else
        {
            //check index is valid
            if (targetIndex >= playerObjects.Count)
                return;
            if (playerObjects[targetIndex] == null)
                return;

            //follow player
            Vector3 pos = playerObjects[targetIndex].transform.position;
            cam.transform.position = new Vector3(pos.x, pos.y, -10);
        }

        if (!IsTyping && controls.Spectator.PreviousPlayer.WasPressedThisFrame())
        {
            targetIndex = GetNextSpectatorIndex(-1);
        }

        if(!IsTyping && controls.Spectator.NextPlayer.WasPressedThisFrame())
        {
            targetIndex = GetNextSpectatorIndex(1);
        }
    }


    private void HandleSettingsInput()
    {
        if (controls.Spectator.Settings.WasPressedThisFrame())
        {
            escMenuUi.SetActive(!escMenuUi.activeSelf);
        }
    }

    private void HandleScoreBoardInput()
    {
        scorebaordUI.SetActive(controls.Spectator.Scoreboard.IsPressed());
    }


    private int GetNextSpectatorIndex(int changeInIndex)
    {
        if(targetIndex + changeInIndex == -1)
        {
            return playerObjects.Count - 1;
        }

        if(targetIndex + changeInIndex == playerObjects.Count)
        {
            return 0;
        }

        return targetIndex + changeInIndex;
    }
}
